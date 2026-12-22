
using CleanArchitecture.Core.Entites.Student;
using static CleanArchitecture.Core.Entites.Enums;

namespace CleanArchitecture.Core.Entites
{
    public class AutomatedNotificationLog:BaseEntity
    {
        public Guid _NotificationLogId { get; set; }
        public int StudentId { get; set; } // FK -> StudentProfile.Id
        public string RecipientPhone { get; set; } = string.Empty;
        public NotificationType NotificationType { get; set; }
        public int? ReferenceEntityId { get; set; } // OfflineSession.Id or Exam.Id, depends on NotificationType
        public string? PayloadJson { get; set; }
        public DeliveryStatus DeliveryStatus { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTimeOffset? SentAt { get; set; }

        // Relations
        public StudentProfile Student { get; set; } = null!;

        public AutomatedNotificationLog() { } // ef core ctor

        public AutomatedNotificationLog(int studentId,
                                        string recipientPhone,
                                        NotificationType notificationType,
                                        Guid createdBy,
                                        int? referenceEntityId = null,
                                        string? payloadJson = null)
        {
            _NotificationLogId = Guid.NewGuid();
            StudentId = studentId;
            RecipientPhone = recipientPhone;
            NotificationType = notificationType;
            ReferenceEntityId = referenceEntityId;
            PayloadJson = payloadJson;
            DeliveryStatus = DeliveryStatus.Queued;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
