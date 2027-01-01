using CleanArchitecture.Core.Entites.Payments;

namespace CleanArchitecture.Core.Interfaces
{
    public interface IPaymentService
    {
        /// <summary>Creates a pending payment for the course and returns the gateway checkout link.</summary>
        Task<PaymentCheckoutResult> CheckoutAsync(Guid studentProfileGuid, Guid courseGuid);

        /// <summary>Paid / pending webhook from the gateway. True means "accepted".</summary>
        Task<bool> HandlePaidWebhookAsync(string rawBody);

        /// <summary>Failed webhook from the gateway. True means "accepted".</summary>
        Task<bool> HandleFailedWebhookAsync(string rawBody);

        /// <summary>
        /// Asks the gateway what really happened to one of the caller's own payments and settles
        /// the row. This is the way out of a payment that sits pending because no webhook arrived.
        /// </summary>
        Task<PaymentReconcileResult> ReconcileAsync(Guid callerProfileGuid, Guid paymentGuid);

        /// <summary>The student's own subscriptions.</summary>
        Task<List<StudentSubscriptionResult>> ReadMySubscriptionsAsync(Guid studentProfileGuid);

        /// <summary>The student's own invoices, including a pending one with its link.</summary>
        Task<List<StudentInvoiceRow>> ReadMyInvoicesAsync(Guid studentProfileGuid);

        /// <summary>Duration, refund terms and the gateway mode shown before paying.</summary>
        PaymentPolicyResult ReadPolicy();

        /// <summary>Every payment of the courses one teacher owns.</summary>
        Task<TeacherPaymentLog> ReadTeacherLogAsync(int teacherUserId);
    }

    /// <summary>What the row looks like after asking the gateway.</summary>
    public class PaymentReconcileResult
    {
        public Guid PaymentId { get; set; }

        /// <summary>"paid", "failed" or "pending".</summary>
        public string Status { get; set; } = "pending";

        public string? FailureReason { get; set; }
    }
}
