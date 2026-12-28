using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CleanArchitecture.Core.Entites;
using CleanArchitecture.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace CleanArchitecture.Service.Notifications
{
    /// <summary>
    /// Posts one notification to the n8n webhook. n8n is what actually talks to WhatsApp;
    /// this side only hands it a signed JSON body.
    ///
    /// It sends the same contract the reset code sends - event, recipientPhone, recipientName
    /// and data at the top level - and reads the same "N8nWebhook" settings that are already on
    /// the host, so the notification path needs no configuration of its own.
    /// </summary>
    public class N8nNotificationDispatcher(IOptions<N8nWebhookOptions> options) : INotificationDispatcher
    {
        private static readonly HttpClient Http = new();

        private readonly N8nWebhookOptions _options = options.Value;

        public async Task<NotificationDispatchResult> DispatchAsync(string eventName, object payload, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_options.Url) || _options.Url.StartsWith("PUT_", StringComparison.OrdinalIgnoreCase))
                return new NotificationDispatchResult { Sent = false, Error = "the n8n webhook url is not configured" };

            // The payload is the anonymous object the notification service builds. The phone and
            // the name travel at the top level because that is what the workflow reads; the rest
            // stays under data.
            var recipientPhone = string.Empty;
            var recipientName = string.Empty;
            var data = new Dictionary<string, string>();

            using (var document = JsonDocument.Parse(JsonSerializer.Serialize(payload)))
            {
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    var value = property.Value.ValueKind == JsonValueKind.String
                        ? property.Value.GetString() ?? string.Empty
                        : property.Value.ToString();

                    if (string.Equals(property.Name, "recipientPhone", StringComparison.OrdinalIgnoreCase))
                        recipientPhone = value;
                    else if (string.Equals(property.Name, "recipientName", StringComparison.OrdinalIgnoreCase))
                        recipientName = value;
                    else
                        // Everything else - including studentName - stays in data, because that is
                        // where the workflow looks for the fields it validates.
                        data[property.Name] = value;
                }
            }

            var body = JsonSerializer.Serialize(new
            {
                @event = eventName,
                recipientPhone,
                recipientName,
                data
            });

            var attempts = Math.Max(1, _options.MaxAttempts);

            for (var attempt = 1; attempt <= attempts; attempt++)
            {
                using var message = new HttpRequestMessage(HttpMethod.Post, _options.Url)
                {
                    Content = new StringContent(body, Encoding.UTF8, "application/json")
                };

                if (!string.IsNullOrWhiteSpace(_options.Secret))
                {
                    message.Headers.TryAddWithoutValidation("X-Bawabtk-Secret", _options.Secret);

                    using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.Secret));
                    var signature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
                    message.Headers.TryAddWithoutValidation("X-Bawabtk-Signature", signature);
                }

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(15));

                try
                {
                    using var response = await Http.SendAsync(message, timeout.Token);
                    var responseBody = await response.Content.ReadAsStringAsync(timeout.Token);

                    if (response.IsSuccessStatusCode)
                        return new NotificationDispatchResult { Sent = true };

                    // The status n8n actually answered is what the log keeps, not a guess.
                    var error = $"n8n answered {(int)response.StatusCode}: {Trim(responseBody, 250)}";

                    if ((int)response.StatusCode is >= 400 and < 500)
                        return new NotificationDispatchResult { Sent = false, Error = error };

                    if (attempt == attempts)
                        return new NotificationDispatchResult { Sent = false, Error = error };
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
                {
                    if (attempt == attempts)
                        return new NotificationDispatchResult { Sent = false, Error = Trim(ex.Message, 250) };
                }

                if (attempt < attempts)
                    await Task.Delay(TimeSpan.FromSeconds(attempt * 2), cancellationToken);
            }

            return new NotificationDispatchResult { Sent = false, Error = "n8n did not answer" };
        }

        private static string Trim(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            return value.Length <= maxLength ? value : value[..maxLength];
        }
    }
}
