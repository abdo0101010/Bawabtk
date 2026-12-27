using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.CourseModules.Specification
{
    public class ReadByCourseIdsSpecification : Specification<CourseModule>
    {
        public ReadByCourseIdsSpecification(int[] courseIds)
        {
            Query.Where(m => courseIds.Contains(m.CourseId));
        }
    }
}
