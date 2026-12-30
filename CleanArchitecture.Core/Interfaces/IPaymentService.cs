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

        /// <summary>The student's own subscriptions.</summary>
        Task<List<StudentSubscriptionResult>> ReadMySubscriptionsAsync(Guid studentProfileGuid);

        /// <summary>The student's own invoices, including a pending one with its link.</summary>
        Task<List<StudentInvoiceRow>> ReadMyInvoicesAsync(Guid studentProfileGuid);

        /// <summary>Duration, refund terms and the gateway mode shown before paying.</summary>
        PaymentPolicyResult ReadPolicy();

        /// <summary>Every payment of the courses one teacher owns.</summary>
        Task<TeacherPaymentLog> ReadTeacherLogAsync(int teacherUserId);
    }
}
