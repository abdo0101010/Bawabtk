namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>
    /// Sends one notification event to the n8n workflow that talks to WhatsApp through Evolution API.
    /// The body is the contract the workflow expects: event, recipientPhone, recipientName, data.
    /// </summary>
    public interface IN8nWebhookService
    {
        Task<bool> SendEventAsync(
            string eventName,
            string recipientPhone,
            string? recipientName,
            IReadOnlyDictionary<string, string> data,
            CancellationToken cancellationToken = default);
    }
}
