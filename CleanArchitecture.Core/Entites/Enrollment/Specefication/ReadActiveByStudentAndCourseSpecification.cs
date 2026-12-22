using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Enrollment.Specefication
{
    /// <summary>The one active enrollment a student may hold for a course.</summary>
    public class ReadActiveByStudentAndCourseSpecification : SingleResultSpecification<Enrollment>
    {
        public ReadActiveByStudentAndCourseSpecification(int studentId, int courseId)
        {
            Query.Where(e => e.StudentId == studentId
                          && e.CourseId == courseId
                          && e.Status == Enums.EnrollmentStatus.Active);
        }
    }
}
