using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Enrollment.Specefication
{
    /// <summary>Active enrollments of a course with the student and his user row.</summary>
    public class ReadActiveCourseWithStudentsSpecification : Specification<Enrollment>
    {
        public ReadActiveCourseWithStudentsSpecification(int courseId)
        {
            Query.Where(e => e.CourseId == courseId && e.Status == Enums.EnrollmentStatus.Active)
                 .Include(e => e.Student)
                 .ThenInclude(s => s.User);
        }
    }
}
