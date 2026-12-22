using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Enrollment.Specefication
{
    /// <summary>Every active enrollment of one student, with the course and its periods.</summary>
    public class ReadActiveByStudentIdSpecification : Specification<Enrollment>
    {
        public ReadActiveByStudentIdSpecification(int studentId)
        {
            Query.Where(e => e.StudentId == studentId && e.Status == Enums.EnrollmentStatus.Active)
                 .Include(e => e.Course)
                 .Include(e => e.SubscriptionPeriods);
        }
    }
}
