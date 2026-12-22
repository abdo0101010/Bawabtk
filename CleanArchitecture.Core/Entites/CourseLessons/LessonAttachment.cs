using static CleanArchitecture.Core.Entites.Enums;

namespace CleanArchitecture.Core.Entites.CourseLessons
{
    public class LessonAttachment : BaseEntity
    {
        public Guid _LessonAttachmentId { get; set; }
        public int LessonId { get; set; } // FK -> CourseLesson.Id
        public string FileName { get; set; } = string.Empty;
        public string? MimeType { get; set; }
        public long SizeBytes { get; set; }
        public string StoragePath { get; set; } = string.Empty; // relative path under wwwroot or a blob url
        public AttachmentKind Kind { get; set; }

        // Relations
        public CourseLesson Lesson { get; set; } = null!;

        public LessonAttachment() { } // ef core ctor

        public LessonAttachment(string fileName,
                                long sizeBytes,
                                string storagePath,
                                AttachmentKind kind,
                                Guid createdBy,
                                string? mimeType = null)
        {
            _LessonAttachmentId = Guid.NewGuid();
            FileName = fileName;
            SizeBytes = sizeBytes;
            StoragePath = storagePath;
            Kind = kind;
            MimeType = mimeType;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
