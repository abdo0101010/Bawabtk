using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Payments.Specification
{
    public class ReadPaymentByIdSpecification : SingleResultSpecification<Payment>
    {
        public ReadPaymentByIdSpecification(Guid paymentId)
        {
            Query.Where(p => p._PaymentId == paymentId);
        }
    }
}
