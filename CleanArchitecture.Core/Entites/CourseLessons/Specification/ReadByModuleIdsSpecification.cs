using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.CourseLessons.Specification
{
    public class ReadByModuleIdsSpecification : Specification<CourseLesson>
    {
        public ReadByModuleIdsSpecification(int[] moduleIds)
        {
            Query.Where(l => moduleIds.Contains(l.ModuleId));
        }
    }
}
