using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.CourseModules.Specification
{
    /// <summary>All modules of a course with their lessons, in display order.</summary>
    public class ReadByCourseIdWithLessonsSpecification : Specification<CourseModule>
    {
        public ReadByCourseIdWithLessonsSpecification(int courseId)
        {
            Query.Where(m => m.CourseId == courseId)
                 .Include(m => m.Lessons)
                 .OrderBy(m => m.SortOrder);
        }
    }
}
