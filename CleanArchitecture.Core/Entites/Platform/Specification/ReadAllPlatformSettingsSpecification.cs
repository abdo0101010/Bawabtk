using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Platform.Specification
{
    /// <summary>Every platform setting, loaded once at startup and for the admin screen.</summary>
    public class ReadAllPlatformSettingsSpecification : Specification<PlatformSetting>
    {
        public ReadAllPlatformSettingsSpecification()
        {
            Query.AsNoTracking();
        }
    }
}
