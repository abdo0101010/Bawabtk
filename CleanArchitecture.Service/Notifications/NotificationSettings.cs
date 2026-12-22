namespace CleanArchitecture.Service.Notifications
{
    /// <summary>Bound from appsettings.json -> "Notifications".</summary>
    public class NotificationSettings
    {
        public N8nSettings N8n { get; set; } = new();
    }

    public class N8nSettings
    {
        /// <summary>Turn it on once the webhook URL and the secret are in place.</summary>
        public bool Enabled { get; set; }

        /// <summary>The n8n webhook URL (production URL from the Webhook node).</summary>
        public string WebhookUrl { get; set; } = string.Empty;

        /// <summary>Shared secret; sent as a header and used to sign the body.</summary>
        public string Secret { get; set; } = string.Empty;

        public int TimeoutSeconds { get; set; } = 20;
    }
}
