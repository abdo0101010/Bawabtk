using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using CleanArchitecture.Core.Interfaces;

namespace CleanArchitecture.Service.Notifications
{
    /// <summary>Bound from appsettings.json -> "N8nWebhook"; the secret lives in an environment variable.</summary>
    public class N8nWebhookOptions
    {
        public string Url { get; set; } = string.Empty;
        public string Secret { get; set; } = string.Empty;
        public int MaxAttempts { get; set; } = 3;
    }

    /// <summary>
    /// Posts one event to the n8n webhook. Retries a couple of times on a network error or a 5xx,
    /// never on a 4xx (a wrong secret or a missing field will not fix itself). Nothing about the
    /// message body or a reset code is written to the log.
    /// </summary>
    public sealed class N8nWebhookService : IN8nWebhookService
    {
        private readonly HttpClient _httpClient;
        private readonly N8nWebhookOptions _options;
        private readonly ILogger<N8nWebhookService> _logger;

        public N8nWebhookService(HttpClient httpClient, Microsoft.Extensions.Options.IOptions<N8nWebhookOptions> options, ILogger<N8nWebhookService> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
            _httpClient.Timeout = TimeSpan.FromSeconds(15);
        }

        public async Task<bool> SendEventAsync(
            string eventName,
            string recipientPhone,
            string? recipientName,
            IReadOnlyDictionary<string, string> data,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_options.Url) || string.IsNullOrWhiteSpace(_options.Secret))
            {
                _logger.LogWarning("N8nWebhook is not configured; skipping event {Event}.", eventName);
                return false;
            }

            var payload = new
            {
                @event = eventName,
                recipientPhone,
                recipientName,
                data
            };

            var maxAttempts = Math.Max(1, _options.MaxAttempts);

            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Post, _options.Url)
                    {
                        Content = JsonContent.Create(payload)
                    };
                    request.Headers.Add("X-Bawabtk-Secret", _options.Secret);

                    using var response = await _httpClient.SendAsync(request, cancellationToken);

                    if (response.IsSuccessStatusCode)
                    {
                        _logger.LogInformation("n8n webhook delivered: event={Event} attempt={Attempt}", eventName, attempt);
                        return true;
                    }

                    _logger.LogWarning("n8n webhook failed: event={Event} attempt={Attempt} status={Status}", eventName, attempt, (int)response.StatusCode);

                    if ((int)response.StatusCode is >= 400 and < 500)
                        return false;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning("n8n webhook error: event={Event} attempt={Attempt} {Message}", eventName, attempt, ex.Message);
                }

                if (attempt < maxAttempts)
                    await Task.Delay(TimeSpan.FromSeconds(attempt * 2), cancellationToken);
            }

            _logger.LogError("n8n webhook gave up after {Attempts} attempts: event={Event}", maxAttempts, eventName);
            return false;
        }
    }
}
