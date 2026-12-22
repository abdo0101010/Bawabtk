using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Subscriptions.Specification
{
    public class ReadActiveByEnrollmentIdSpecification : SingleResultSpecification<SubscriptionPeriod>
    {
        public ReadActiveByEnrollmentIdSpecification(int enrollmentId)
        {
            Query.Where(p => p.EnrollmentId == enrollmentId
                          && p.Status == Enums.SubscriptionStatus.Active);
        }
    }
}
