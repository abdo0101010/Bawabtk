namespace CleanArchitecture.Core.Entites.Payments
{
    /// <summary>What POST /Payment/Checkout returns to the student's browser.</summary>
    public class PaymentCheckoutResult
    {
        public Guid PaymentId { get; set; }
        public string? PaymentUrl { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "EGP";
        public bool AlreadyActive { get; set; }
        /// <summary>pending = an invoice is waiting to be paid, active = the course is already open.</summary>
        public string Status { get; set; } = "pending";
    }

    /// <summary>One row of GET /Payment/Subscriptions.</summary>
    public class StudentSubscriptionResult
    {
        public Guid CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTimeOffset? StartsAt { get; set; }
        public DateTimeOffset? EndsAt { get; set; }
        public decimal AmountPaid { get; set; }
        public bool IsActive { get; set; }
    }
}
