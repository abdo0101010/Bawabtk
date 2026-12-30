using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Payments.Specification
{
    /// <summary>Every invoice of a set of enrollments, newest first.</summary>
    public class ReadPaymentsByEnrollmentIdsSpecification : Specification<Payment>
    {
        public ReadPaymentsByEnrollmentIdsSpecification(List<int> enrollmentIds)
        {
            Query.Where(p => enrollmentIds.Contains(p.EnrollmentId))
                 .Include(p => p.Enrollment)
                 .ThenInclude(e => e.Course)
                 .OrderByDescending(p => p.CreatedOn);
        }
    }
}
