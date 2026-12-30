namespace CleanArchitecture.Service.Payments
{
    /// <summary>
    /// Bound from appsettings.json -> "PaymentSettings".
    /// Nothing here has a real value in the repository; the placeholders are filled in
    /// from the gateway dashboard.
    /// </summary>
    public class PaymentSettings
    {
        /// <summary>Currency sent to the gateway, ISO code.</summary>
        public string Currency { get; set; } = "EGP";

        /// <summary>How long a paid subscription lasts. 0 means no end date.</summary>
        public int DefaultSubscriptionMonths { get; set; }

        /// <summary>The refund terms shown to the student before paying. Set by the business.</summary>
        public string RefundPolicyText { get; set; } = string.Empty;

        /// <summary>
        /// Only for local testing: accepts a webhook that has no valid signature.
        /// Keep it false everywhere real money moves.
        /// </summary>
        public bool AllowUnsignedWebhooks { get; set; }

        public FawaterakSettings Fawaterak { get; set; } = new();
    }

    public class FawaterakSettings
    {
        /// <summary>https://app.fawaterk.com for live, https://staging.fawaterk.com for staging.</summary>
        public string BaseUrl { get; set; } = "https://app.fawaterk.com";

        /// <summary>Dashboard -> Integrations -> OAuth client credentials -> Client ID.</summary>
        public string ClientId { get; set; } = string.Empty;

        /// <summary>Dashboard -> Integrations -> OAuth client credentials -> Client secret.</summary>
        public string ClientSecret { get; set; } = string.Empty;

        /// <summary>The vendor API key, used to verify the HMAC on webhooks.</summary>
        public string WebhookHashKey { get; set; } = string.Empty;

        /// <summary>
        /// Second accepted webhook key while we confirm which one Fawaterak signs with: the dashboard
        /// labels the 50-char HASH API key for webhook matching, while the config has held the providerKey.
        /// TEMPORARY: once a real payment arrives, keep the key that matched and delete the other.
        /// </summary>
        public string? WebhookHashKeyAlt { get; set; }

        public string SuccessUrl { get; set; } = string.Empty;
        public string FailUrl { get; set; } = string.Empty;
        public string PendingUrl { get; set; } = string.Empty;

        /// <summary>Public URL of POST /Payment/Callback, sent with every transaction.</summary>
        public string CallbackUrl { get; set; } = string.Empty;

        /// <summary>Public URL of POST /Payment/Callback/Failed, set in the dashboard.</summary>
        public string FailedCallbackUrl { get; set; } = string.Empty;
    }
}
