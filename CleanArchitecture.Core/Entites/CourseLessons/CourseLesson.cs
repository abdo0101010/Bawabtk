using CleanArchitecture.Core.Entites.CourseModules;
using MongoDB.Bson;

namespace CleanArchitecture.Core.Entites.CourseLessons
{
    public class CourseLesson : BaseEntity
    {
        public Guid _LessonId { get; set; }
        public int ModuleId { get; set; } // FK -> CourseModule.Id
        public string Title { get; set; } = string.Empty;
        public string? VideoUrl { get; set; }
        public string? PdfUrl { get; set; }
        public int DurationInMinutes { get; set; }
        /// <summary>The real length of the lesson video in seconds. When it is known, the minutes
        /// column is the ceiling of it, so every screen that still shows whole minutes keeps working.</summary>
        public int DurationSeconds { get; set; }
        public int SortOrder { get; set; }
        public bool IsFreePreview { get; set; }

        // Relations
        public CourseModule Module { get; set; } = null!;
        public List<LessonAttachment> Attachments { get; set; } = new();

        public CourseLesson() { } // ef core ctor

        public CourseLesson(
                            string title,
                            string? videoUrl,
                            string? pdfUrl,
                            int durationInMinutes,
                            int sortOrder,
                            bool isFreePreview,
                            Guid createdBy,
                            int durationSeconds = 0)
        {
            _LessonId = Guid.NewGuid();
            Title = title;
            VideoUrl = videoUrl;
            PdfUrl = pdfUrl;
            DurationSeconds = durationSeconds > 0 ? durationSeconds : durationInMinutes * 60;
            DurationInMinutes = durationSeconds > 0 ? (durationSeconds + 59) / 60 : durationInMinutes;
            SortOrder = sortOrder;
            IsFreePreview = isFreePreview;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
        public void SetModule(CourseModule courseModule) => Module = courseModule;
        public void Update(string title,  string? videoUrl,string? pdfUrl, int durationInMinutes, int sortOrder, bool isFreePreview, int durationSeconds = 0)
        {
            Title = title;
            VideoUrl = videoUrl;
            PdfUrl = pdfUrl;
            DurationSeconds = durationSeconds > 0 ? durationSeconds : durationInMinutes * 60;
            DurationInMinutes = durationSeconds > 0 ? (durationSeconds + 59) / 60 : durationInMinutes;
            SortOrder = sortOrder;
            IsFreePreview = isFreePreview;
        }

    }
}
