namespace CleanArchitecture.Core.Entites.Platform
{
    /// <summary>
    /// One platform-wide setting the admin may change from the admin panel. Only plain,
    /// non-secret values live here; keys and passwords stay in appsettings and never leave it.
    /// </summary>
    public class PlatformSetting : BaseEntity
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }
}
