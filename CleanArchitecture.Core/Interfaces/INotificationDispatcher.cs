using CleanArchitecture.Core.Entites;

namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>
    /// Sends one notification payload out of the API. The n8n webhook is today's
    /// implementation; WhatsApp or email can sit behind the same interface later.
    /// </summary>
    public interface INotificationDispatcher
    {
        Task<NotificationDispatchResult> DispatchAsync(string eventName, object payload, CancellationToken cancellationToken = default);
    }
}
