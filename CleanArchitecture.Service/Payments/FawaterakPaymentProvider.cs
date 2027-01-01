using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CleanArchitecture.Core.Interfaces;

namespace CleanArchitecture.Service.Payments
{
    /// <summary>
    /// Fawaterak API v3 (https://app.fawaterk.com/documentation).
    /// Auth is OAuth2 client credentials (POST /oauth/token); the hosted checkout link is
    /// POST /api/v3/createTransaction without payment_method_id, and comes back in data.url.
    /// </summary>
    public class FawaterakPaymentProvider(PaymentSettings settings) : IPaymentProvider
    {
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
        private static readonly SemaphoreSlim TokenLock = new(1, 1);

        private static string? _cachedToken;
        private static string? _cachedTokenClientId;
        private static DateTimeOffset _cachedTokenExpiresAt = DateTimeOffset.MinValue;

        private readonly PaymentSettings _settings = settings;

        public string Name => "Fawaterak";

        public async Task<PaymentLinkResult> CreatePaymentLinkAsync(PaymentLinkRequest request, CancellationToken cancellationToken = default)
        {
            var options = _settings.Fawaterak ?? new FawaterakSettings();
            EnsureConfigured(options);

            var token = await GetAccessTokenAsync(options, cancellationToken);

            var customer = new Dictionary<string, object?>
            {
                ["first_name"] = string.IsNullOrWhiteSpace(request.CustomerFirstName) ? "Student" : request.CustomerFirstName,
                ["last_name"] = string.IsNullOrWhiteSpace(request.CustomerLastName) ? "Bawabtk" : request.CustomerLastName,
                ["customer_unique_id"] = request.StudentId.ToString()
            };

            if (!string.IsNullOrWhiteSpace(request.CustomerEmail))
                customer["email"] = request.CustomerEmail;
            if (!string.IsNullOrWhiteSpace(request.CustomerPhone))
                customer["phone"] = request.CustomerPhone;

            var redirectionUrls = new Dictionary<string, object?>();
            if (!string.IsNullOrWhiteSpace(options.SuccessUrl)) redirectionUrls["successUrl"] = options.SuccessUrl;
            if (!string.IsNullOrWhiteSpace(options.FailUrl)) redirectionUrls["failUrl"] = options.FailUrl;
            if (!string.IsNullOrWhiteSpace(options.PendingUrl)) redirectionUrls["pendingUrl"] = options.PendingUrl;
            if (!string.IsNullOrWhiteSpace(options.CallbackUrl)) redirectionUrls["webhookUrl"] = options.CallbackUrl;

            var body = new Dictionary<string, object?>
            {
                ["cartTotal"] = request.Amount,
                ["currency"] = string.IsNullOrWhiteSpace(request.Currency) ? "EGP" : request.Currency,
                ["list_style"] = "h",
                ["customer"] = customer,
                ["cartItems"] = new object[]
                {
                    new Dictionary<string, object?>
                    {
                        ["name"] = string.IsNullOrWhiteSpace(request.ItemName) ? "Course subscription" : request.ItemName,
                        ["price"] = request.Amount,
                        ["quantity"] = 1
                    }
                },
                // pay_load comes back on the webhook, so this is how the row is found again.
                ["pay_load"] = new Dictionary<string, object?>
                {
                    ["payment_id"] = request.PaymentId.ToString(),
                    ["course_id"] = request.CourseId.ToString(),
                    ["student_id"] = request.StudentId.ToString()
                },
                ["redirectionUrls"] = redirectionUrls,
                ["sendEmail"] = false,
                ["sendSMS"] = false
            };

            using var message = new HttpRequestMessage(HttpMethod.Post, $"{options.BaseUrl.TrimEnd('/')}/api/v3/createTransaction")
            {
                Content = JsonContent.Create(body)
            };
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await Http.SendAsync(message, cancellationToken);
            var raw = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"Fawaterak createTransaction failed with {(int)response.StatusCode}: {raw}");

            using var document = JsonDocument.Parse(raw);
            var data = document.RootElement.TryGetProperty("data", out var inner) ? inner : document.RootElement;

            var url = GetString(data, "url") ?? GetString(data, "short_url");
            if (string.IsNullOrWhiteSpace(url))
                throw new InvalidOperationException($"Fawaterak did not return a checkout url: {raw}");

            var reference = GetString(data, "intent_key") ?? GetString(data, "transaction_key") ?? GetString(data, "invoiceKey");

            return new PaymentLinkResult(url!, reference);
        }

        /// <summary>
        /// POST /api/v3/getTransactionData with the intent key we stored when the checkout was
        /// created. `paid` is 1 when the money went through, otherwise 0, and status_text says
        /// what happened. This is what closes the hole when a webhook never arrives.
        /// </summary>
        public async Task<PaymentTransactionStatus?> GetTransactionStatusAsync(string providerReference, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(providerReference))
                return null;

            var options = _settings.Fawaterak ?? new FawaterakSettings();

            if (!IsConfigured(options))
                return null;

            var token = await GetAccessTokenAsync(options, cancellationToken);

            using var message = new HttpRequestMessage(HttpMethod.Post, $"{options.BaseUrl.TrimEnd('/')}/api/v3/getTransactionData")
            {
                Content = JsonContent.Create(new Dictionary<string, object?> { ["intent_key"] = providerReference })
            };
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await Http.SendAsync(message, cancellationToken);

            if (!response.IsSuccessStatusCode)
                return null;

            var raw = await response.Content.ReadAsStringAsync(cancellationToken);

            using var document = JsonDocument.Parse(raw);
            var data = document.RootElement.TryGetProperty("data", out var inner) ? inner : document.RootElement;

            var paid = false;
            if (data.TryGetProperty("paid", out var paidElement))
                paid = paidElement.ValueKind == JsonValueKind.Number ? paidElement.GetInt32() == 1 : paidElement.ValueKind == JsonValueKind.True;

            var statusText = GetString(data, "status_text") ?? GetString(data, "status");

            return new PaymentTransactionStatus(paid, statusText);
        }

        private static bool IsConfigured(FawaterakSettings options)
        {
            return !string.IsNullOrWhiteSpace(options.ClientId)
                && !string.IsNullOrWhiteSpace(options.ClientSecret)
                && !string.IsNullOrWhiteSpace(options.BaseUrl);
        }

        private static void EnsureConfigured(FawaterakSettings options)
        {
            if (string.IsNullOrWhiteSpace(options.ClientId) || options.ClientId.StartsWith("PUT_", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("PaymentSettings:Fawaterak:ClientId is not configured.");

            if (string.IsNullOrWhiteSpace(options.ClientSecret) || options.ClientSecret.StartsWith("PUT_", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("PaymentSettings:Fawaterak:ClientSecret is not configured.");

            if (string.IsNullOrWhiteSpace(options.BaseUrl))
                throw new InvalidOperationException("PaymentSettings:Fawaterak:BaseUrl is not configured.");
        }

        private static async Task<string> GetAccessTokenAsync(FawaterakSettings options, CancellationToken cancellationToken)
        {
            if (IsTokenUsable(options))
                return _cachedToken!;

            await TokenLock.WaitAsync(cancellationToken);
            try
            {
                if (IsTokenUsable(options))
                    return _cachedToken!;

                var form = new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = options.ClientId,
                    ["client_secret"] = options.ClientSecret
                };

                using var message = new HttpRequestMessage(HttpMethod.Post, $"{options.BaseUrl.TrimEnd('/')}/oauth/token")
                {
                    Content = JsonContent.Create(form)
                };

                using var response = await Http.SendAsync(message, cancellationToken);
                var raw = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    throw new InvalidOperationException($"Fawaterak token request failed with {(int)response.StatusCode}. Check ClientId and ClientSecret: {raw}");

                using var document = JsonDocument.Parse(raw);
                var token = GetString(document.RootElement, "access_token");
                if (string.IsNullOrWhiteSpace(token))
                    throw new InvalidOperationException($"Fawaterak did not return an access_token: {raw}");

                var expiresIn = document.RootElement.TryGetProperty("expires_in", out var expires) && expires.TryGetInt32(out var seconds)
                    ? seconds
                    : 3600;

                _cachedToken = token;
                _cachedTokenClientId = options.ClientId;
                // Renew a minute before the gateway does.
                _cachedTokenExpiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(60, expiresIn - 60));

                return token!;
            }
            finally
            {
                TokenLock.Release();
            }
        }

        private static bool IsTokenUsable(FawaterakSettings options)
        {
            return _cachedToken != null
                   && _cachedTokenClientId == options.ClientId
                   && DateTimeOffset.UtcNow < _cachedTokenExpiresAt;
        }

        private static string? GetString(JsonElement element, string name)
        {
            if (!element.TryGetProperty(name, out var value))
                return null;

            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.ToString(),
                _ => null
            };
        }
    }
}
