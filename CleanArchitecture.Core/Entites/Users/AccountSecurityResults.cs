namespace CleanArchitecture.Core.Entites.Users
{
    /// <summary>Answer to "I forgot my password".</summary>
    public class PasswordResetRequestResult
    {
        public bool Sent { get; set; }
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Only filled while there is no email delivery in the project: the raw token the user
        /// would otherwise receive by email. Empty when the account was not found.
        /// </summary>
        public string? ResetToken { get; set; }

        public DateTimeOffset? ExpiresAt { get; set; }
    }

    /// <summary>An access token plus the refresh token that renews it.</summary>
    public class TokenPairResult
    {
        public string AccessToken { get; set; } = string.Empty;
        public DateTimeOffset AccessTokenExpiresAt { get; set; }
        public string RefreshToken { get; set; } = string.Empty;
        public DateTimeOffset RefreshTokenExpiresAt { get; set; }
        public Guid UserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }
}
