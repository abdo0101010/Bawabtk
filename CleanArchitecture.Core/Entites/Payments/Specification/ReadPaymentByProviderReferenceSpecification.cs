using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Payments.Specification
{
    /// <summary>Fallback lookup when a webhook carries the gateway reference only.</summary>
    public class ReadPaymentByProviderReferenceSpecification : SingleResultSpecification<Payment>
    {
        public ReadPaymentByProviderReferenceSpecification(string providerReference)
        {
            Query.Where(p => p.ProviderReference == providerReference)
                 .OrderByDescending(p => p.CreatedOn);
        }
    }
}
