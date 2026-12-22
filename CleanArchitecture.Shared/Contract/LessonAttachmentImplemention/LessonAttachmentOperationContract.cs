using static CleanArchitecture.Core.Entites.Enums;

namespace CleanArchitecture.Shared.Contract.LessonAttachmentImplemention
{
    public class LessonAttachmentOperationContract
    {
        public Guid LessonId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string? MimeType { get; set; }
        public long SizeBytes { get; set; }
        public string StoragePath { get; set; } = string.Empty;
        public AttachmentKind Kind { get; set; } = AttachmentKind.Other;
    }
}
