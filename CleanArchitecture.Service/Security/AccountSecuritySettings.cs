namespace CleanArchitecture.Service.Security
{
    /// <summary>Bound from appsettings.json -> "Security".</summary>
    public class AccountSecuritySettings
    {
        /// <summary>How long a password reset code stays valid.</summary>
        public int PasswordResetCodeMinutes { get; set; } = 10;

        /// <summary>How many wrong codes are accepted before the code is burnt.</summary>
        public int PasswordResetMaxAttempts { get; set; } = 3;

        /// <summary>Seconds before the same account may ask for another code.</summary>
        public int PasswordResetRequestCooldownSeconds { get; set; } = 60;

        /// <summary>Codes an account may ask for in one hour.</summary>
        public int PasswordResetRequestsPerHour { get; set; } = 5;

        /// <summary>How long a refresh token stays valid.</summary>
        public int RefreshTokenDays { get; set; } = 30;

        /// <summary>
        /// How long an access token stays valid, in minutes. Short by design: the refresh token
        /// (RefreshTokenDays) is what keeps a session alive.
        /// </summary>
        public int AccessTokenMinutes { get; set; } = 60;

        /// <summary>The mailbox that delivers reset codes.</summary>
        public SmtpSettings Smtp { get; set; } = new();
    }

    /// <summary>
    /// Outgoing mail. The password is the SMTP credential of the project mailbox, set on the
    /// host and never committed: an empty Host means "email is off" and the code goes by WhatsApp.
    /// </summary>
    public class SmtpSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public string User { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromAddress { get; set; } = string.Empty;
        public string FromName { get; set; } = "بوابتك";
        public bool EnableSsl { get; set; } = true;

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(Host) &&
            !Host.StartsWith("PUT_", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(FromAddress);
    }
}
