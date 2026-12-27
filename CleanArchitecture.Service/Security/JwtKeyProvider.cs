namespace CleanArchitecture.Service.Security
{
    /// <summary>
    /// The key every access token is signed with. It is read from configuration
    /// (Security:JwtKey, or the BAWABTK_JWT_KEY environment variable) and falls back to the old
    /// constant so an existing deployment keeps working until the key is actually rotated.
    /// </summary>
    public static class JwtKeyProvider
    {
        public const string FallbackKey = "this is my custom Secret key for authentication";

        public static string Value { get; private set; } = FallbackKey;

        /// <summary>
        /// How long an access token lives. Short on purpose: the refresh token carries the long
        /// session, so a stolen access token stops working quickly.
        /// </summary>
        public static int AccessTokenMinutes { get; private set; } = 60;

        public static void Configure(string? key, int? accessTokenMinutes = null)
        {
            if (!string.IsNullOrWhiteSpace(key))
                Value = key.Trim();

            if (accessTokenMinutes.HasValue && accessTokenMinutes.Value > 0)
                AccessTokenMinutes = accessTokenMinutes.Value;
        }
    }
}
