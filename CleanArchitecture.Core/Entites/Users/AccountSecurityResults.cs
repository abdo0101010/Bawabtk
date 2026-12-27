namespace CleanArchitecture.Core.Entites.Users
{
    /// <summary>
    /// Answer to "I forgot my password". The same object for a known and an unknown account:
    /// the caller must not be able to tell which one it was.
    /// </summary>
    public class PasswordResetRequestResult
    {
        /// <summary>True when a code actually went out. Never sent to the client.</summary>
        public bool Sent { get; set; }

        public string Message { get; set; } = string.Empty;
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
