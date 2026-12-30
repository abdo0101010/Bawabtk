using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Platform.Specification
{
    /// <summary>One setting row by its key.</summary>
    public class ReadPlatformSettingSpecification : SingleResultSpecification<PlatformSetting>
    {
        public ReadPlatformSettingSpecification(string key)
        {
            Query.Where(s => s.Key == key);
        }
    }
}
