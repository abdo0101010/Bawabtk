using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Courses.Specification
{
    /// <summary>The public catalogue: only courses a teacher published, newest first.</summary>
    public class PublishedCoursesSpecification : Specification<Course>
    {
        public PublishedCoursesSpecification()
        {
            Query.Where(c => c.IsPublished)
                 .OrderByDescending(c => c.CreatedOn);
        }
    }

    public class PublishedCourseByIdSpecification : SingleResultSpecification<Course>
    {
        public PublishedCourseByIdSpecification(Guid courseId)
        {
            Query.Where(c => c._CourseId == courseId && c.IsPublished);
        }
    }
}
