using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CleanArchitecture.Core.Entites;
using CleanArchitecture.Core.Interfaces;

namespace CleanArchitecture.Service.Notifications
{
    /// <summary>
    /// Posts one notification to an n8n webhook. n8n is what actually talks to WhatsApp;
    /// this side only hands it a signed JSON body.
    /// </summary>
    public class N8nNotificationDispatcher(NotificationSettings settings) : INotificationDispatcher
    {
        private static readonly HttpClient Http = new();

        private readonly NotificationSettings _settings = settings;

        public async Task<NotificationDispatchResult> DispatchAsync(string eventName, object payload, CancellationToken cancellationToken = default)
        {
            var options = _settings.N8n ?? new N8nSettings();

            if (!options.Enabled)
                return new NotificationDispatchResult { Sent = false, Error = "n8n is turned off in the configuration" };

            if (string.IsNullOrWhiteSpace(options.WebhookUrl) || options.WebhookUrl.StartsWith("PUT_", StringComparison.OrdinalIgnoreCase))
                return new NotificationDispatchResult { Sent = false, Error = "the n8n webhook url is not configured" };

            var body = JsonSerializer.Serialize(new
            {
                @event = eventName,
                sentAt = DateTimeOffset.Now,
                data = payload
            });

            using var message = new HttpRequestMessage(HttpMethod.Post, options.WebhookUrl)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };

            if (!string.IsNullOrWhiteSpace(options.Secret))
            {
                message.Headers.TryAddWithoutValidation("X-Bawabtk-Secret", options.Secret);

                using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(options.Secret));
                var signature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
                message.Headers.TryAddWithoutValidation("X-Bawabtk-Signature", signature);
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, options.TimeoutSeconds)));

            try
            {
                using var response = await Http.SendAsync(message, timeout.Token);
                var responseBody = await response.Content.ReadAsStringAsync(timeout.Token);

                if (!response.IsSuccessStatusCode)
                    return new NotificationDispatchResult
                    {
                        Sent = false,
                        Error = $"n8n answered {(int)response.StatusCode}: {Trim(responseBody, 250)}"
                    };

                return new NotificationDispatchResult { Sent = true };
            }
            catch (Exception ex)
            {
                return new NotificationDispatchResult { Sent = false, Error = Trim(ex.Message, 250) };
            }
        }

        private static string Trim(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            return value.Length <= maxLength ? value : value[..maxLength];
        }
    }
}
