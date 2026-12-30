
namespace CleanArchitecture.Core.Entites
{
    public class Enums
    {
        public enum UserRole { Teacher = 1, Assistant = 2, Student = 3, Parent = 4, SuperAdmin = 5 }
        public enum CourseType { OnlineOnly = 1, OfflineCenterOnly = 2, Hybrid = 3 }
        public enum SubscriptionType { Online = 1, Offline = 2, Hybrid = 3 }
        public enum EnrollmentStatus { Active = 1, Expired = 2, Suspended = 3, Pending = 4 }
        public enum SessionStatus { Scheduled = 1, ActiveScanning = 2, Closed = 3 }
        public enum AttendanceStatus { Present = 1, Late = 2, Absent = 3 }
        public enum NotificationType { UnifiedBarcodeWelcome = 1, AbsenceAlert = 2, LowGradeAlert = 3, MonthlyReport = 4, ExamResult = 5 }
        public enum DeliveryStatus { Queued = 1, SentToN8n = 2, DeliveredToWhatsApp = 3, Failed = 4 }
        public enum SubscriptionStatus { Pending = 1, Active = 2, Expired = 3, Cancelled = 4 }
        public enum PaymentMethod { Card = 1, Wallet = 2, Fawry = 3, BankTransfer = 4, Cash = 5 }
        public enum PaymentStatus { Pending = 1, Paid = 2, Failed = 3, Refunded = 4 }
        public enum AttemptStatus { InProgress = 1, Submitted = 2, Graded = 3, Expired = 4 }
        public enum AttachmentKind { Video = 1, Pdf = 2, Other = 3 }
    }
}
