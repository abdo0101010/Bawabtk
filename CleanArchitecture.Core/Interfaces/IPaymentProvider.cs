namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>
    /// One payment gateway behind a small surface: create a hosted checkout link.
    /// Everything else (the pending row, the idempotent callback, the subscription)
    /// belongs to us, so switching gateway means another implementation of this.
    /// </summary>
    public interface IPaymentProvider
    {
        string Name { get; }

        Task<PaymentLinkResult> CreatePaymentLinkAsync(PaymentLinkRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// What the gateway itself says about a transaction we created. Null when it cannot tell
        /// us (unknown reference, gateway down), so the caller keeps the row as it is.
        /// </summary>
        Task<PaymentTransactionStatus?> GetTransactionStatusAsync(string providerReference, CancellationToken cancellationToken = default);
    }

    public sealed class PaymentLinkRequest
    {
        public Guid PaymentId { get; init; }
        public Guid CourseId { get; init; }
        public Guid StudentId { get; init; }
        public string ItemName { get; init; } = string.Empty;
        public decimal Amount { get; init; }
        public string Currency { get; init; } = "EGP";
        public string CustomerFirstName { get; init; } = string.Empty;
        public string CustomerLastName { get; init; } = string.Empty;
        public string? CustomerEmail { get; init; }
        public string? CustomerPhone { get; init; }
    }

    public sealed record PaymentLinkResult(string Url, string? ProviderReference);

    /// <summary>The gateway's own verdict on one transaction.</summary>
    public sealed record PaymentTransactionStatus(bool Paid, string? StatusText);
}
