using static CleanArchitecture.Core.Entites.Enums;

namespace CleanArchitecture.Shared.Contract.LessonAttachmentImplemention
{
    public class LessonAttachmentContract
    {
        public Guid LessonAttachmentId { get; set; }
        public Guid LessonId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string? MimeType { get; set; }
        public long SizeBytes { get; set; }
        public string Url { get; set; } = string.Empty;
        public AttachmentKind Kind { get; set; }
        public DateTimeOffset UploadedAt { get; set; }
    }
}
