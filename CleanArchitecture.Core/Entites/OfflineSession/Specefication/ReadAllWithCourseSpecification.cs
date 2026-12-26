using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.OfflineSession.Specefication
{
    /// <summary>Every session with its course, so the caller's own courses can be picked out.</summary>
    public class ReadAllWithCourseSpecification : Specification<OfflineSession>
    {
        public ReadAllWithCourseSpecification()
        {
            Query.Include(s => s.Course);
        }
    }
}
