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

    /// <summary>One row of GET /Payment/MyInvoices: the student's own invoices, pending one included.</summary>
    public class StudentInvoiceRow
    {
        public Guid PaymentId { get; set; }
        /// <summary>The provider invoice reference, or the first payment-id segment while no invoice exists.</summary>
        public string InvoiceNumber { get; set; } = string.Empty;
        public Guid CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "EGP";
        public string Status { get; set; } = string.Empty;
        public string? InvoiceUrl { get; set; }
        public DateTimeOffset CreatedOn { get; set; }
        public DateTimeOffset? PaidAt { get; set; }
        public string? FailureReason { get; set; }
    }

    /// <summary>GET /Payment/Policy: what a student is buying and the mode the gateway is in.</summary>
    public class PaymentPolicyResult
    {
        public int SubscriptionDurationMonths { get; set; }
        public string DurationText { get; set; } = string.Empty;
        public string RefundPolicyText { get; set; } = string.Empty;
        public string Currency { get; set; } = "EGP";
        public string Provider { get; set; } = "Fawaterak";
        public string Mode { get; set; } = "live";
        public bool ProviderConfigured { get; set; }
    }

    /// <summary>One row of GET /Payment/Log: a payment on one of the teacher's courses.</summary>
    public class TeacherPaymentRow
    {
        public Guid PaymentId { get; set; }
        /// <summary>The provider invoice reference, or the first payment-id segment while no invoice exists.</summary>
        public string InvoiceNumber { get; set; } = string.Empty;
        public Guid CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "EGP";
        public string Status { get; set; } = string.Empty;
        public string? Provider { get; set; }
        public string? InvoiceUrl { get; set; }
        public DateTimeOffset CreatedOn { get; set; }
        public DateTimeOffset? PaidAt { get; set; }
        public string? FailureReason { get; set; }
    }

    /// <summary>GET /Payment/Log: the rows plus whether the gateway is wired and in which mode.</summary>
    public class TeacherPaymentLog
    {
        public bool ProviderConfigured { get; set; }
        public string Provider { get; set; } = "Fawaterak";
        public string Mode { get; set; } = "live";
        public List<TeacherPaymentRow> Payments { get; set; } = new();
    }
}
