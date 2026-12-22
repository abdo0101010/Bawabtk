namespace CleanArchitecture.Core.Entites
{
    /// <summary>One row of the notification log, as the teacher sees it.</summary>
    public class NotificationLogResult
    {
        public Guid NotificationLogId { get; set; }
        public Guid StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string RecipientPhone { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string DeliveryStatus { get; set; } = string.Empty;
        public DateTimeOffset? SentAt { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTimeOffset CreatedOn { get; set; }
    }

    /// <summary>What the dispatcher reports back about one attempt.</summary>
    public class NotificationDispatchResult
    {
        public bool Sent { get; set; }
        public string? Error { get; set; }
    }
}
