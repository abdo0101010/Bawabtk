namespace CleanArchitecture.Service.Security
{
    /// <summary>Bound from appsettings.json -> "Security".</summary>
    public class AccountSecuritySettings
    {
        /// <summary>How long a password reset token stays valid.</summary>
        public int PasswordResetTokenMinutes { get; set; } = 30;

        /// <summary>
        /// There is no email sender in the project yet, so the reset token is returned in the
        /// response so it can be tested. Turn this off as soon as email is wired up.
        /// </summary>
        public bool ReturnPasswordResetTokenInResponse { get; set; } = true;

        /// <summary>How long a refresh token stays valid.</summary>
        public int RefreshTokenDays { get; set; } = 30;

        /// <summary>
        /// How long an access token stays valid, in minutes. Short by design: the refresh token
        /// (RefreshTokenDays) is what keeps a session alive.
        /// </summary>
        public int AccessTokenMinutes { get; set; } = 60;

        /// <summary>Older setting, no longer used. AccessTokenMinutes replaced it.</summary>
        public int AccessTokenDays { get; set; } = 7;
    }
}
