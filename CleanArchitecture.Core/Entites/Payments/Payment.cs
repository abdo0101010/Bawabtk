using static CleanArchitecture.Core.Entites.Enums;

namespace CleanArchitecture.Core.Entites.Payments
{
    public class Payment : BaseEntity
    {
        public Guid _PaymentId { get; set; }
        public int EnrollmentId { get; set; } // FK -> Enrollment.Id
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "EGP";
        public PaymentMethod Method { get; set; }
        public PaymentStatus Status { get; set; }
        public string? Provider { get; set; }          // e.g. Fawaterak
        public string? ProviderReference { get; set; } // invoice / transaction id from the provider
        public string? PaymentUrl { get; set; }        // hosted checkout link, reused while the invoice is pending
        public DateTimeOffset? PaidAt { get; set; }
        public string? FailureReason { get; set; }

        // Relations
        public CleanArchitecture.Core.Entites.Enrollment.Enrollment Enrollment { get; set; } = null!;

        public Payment() { } // ef core ctor

        public Payment(int enrollmentId,
                       decimal amount,
                       PaymentMethod method,
                       Guid createdBy,
                       string currency = "EGP",
                       string? provider = null,
                       string? providerReference = null)
        {
            _PaymentId = Guid.NewGuid();
            EnrollmentId = enrollmentId;
            Amount = amount;
            Currency = currency;
            Method = method;
            Status = PaymentStatus.Pending;
            Provider = provider;
            ProviderReference = providerReference;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
