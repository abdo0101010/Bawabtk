using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Payments.Specification
{
    /// <summary>An unpaid payment that already has a live provider link, so the same invoice is reused.</summary>
    public class ReadPendingPaymentByEnrollmentSpecification : SingleResultSpecification<Payment>
    {
        public ReadPendingPaymentByEnrollmentSpecification(int enrollmentId, DateTimeOffset notBefore)
        {
            Query.Where(p => p.EnrollmentId == enrollmentId
                          && p.Status == Enums.PaymentStatus.Pending
                          && p.PaymentUrl != null
                          && p.PaymentUrl != ""
                          && p.CreatedOn >= notBefore)
                 .OrderByDescending(p => p.CreatedOn);
        }
    }
}
