using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Enrollment.Specefication
{
    /// <summary>A checkout that was started and not paid yet, so it can be reused.</summary>
    public class ReadPendingByStudentAndCourseSpecification : SingleResultSpecification<Enrollment>
    {
        public ReadPendingByStudentAndCourseSpecification(int studentId, int courseId)
        {
            Query.Where(e => e.StudentId == studentId
                          && e.CourseId == courseId
                          && e.Status == Enums.EnrollmentStatus.Pending)
                 .OrderByDescending(e => e.CreatedOn);
        }
    }
}
