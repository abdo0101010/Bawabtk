namespace CleanArchitecture.Core.Entites.Courses.Results
{
    /// <summary>One card on the public catalogue: enough for a visitor to decide, nothing private.</summary>
    public class PublicCourseSummary
    {
        public Guid CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ThumbnailUrl { get; set; }
        public string CourseType { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string GradeLevel { get; set; } = string.Empty;
        public int LessonCount { get; set; }
        public string InstructorName { get; set; } = string.Empty;

        /// <summary>The teacher's photo, or null when he has not uploaded one.</summary>
        public string? InstructorPhotoUrl { get; set; }
    }
}

namespace CleanArchitecture.Core.Entites.Courses.Results
{
    /// <summary>
    /// One module of a public course: its title and where it sits in the course. A visitor sees the
    /// structure, never the material.
    /// </summary>
    public class PublicModule
    {
        public string Title { get; set; } = string.Empty;
        public int Order { get; set; }
        public List<PublicLesson> Lessons { get; set; } = new();
    }

    /// <summary>
    /// One lesson as a visitor sees it: enough to judge the course, with nothing that could reach
    /// the video, the PDF or an attachment. No URL of any kind belongs here.
    /// </summary>
    public class PublicLesson
    {
        public string Title { get; set; } = string.Empty;
        public int Order { get; set; }
        public int DurationMinutes { get; set; }
        public int DurationSeconds { get; set; }
        public bool IsFreePreview { get; set; }
    }

    /// <summary>The public course page: the card fields plus the structure.</summary>
    public class PublicCourseDetail
    {
        public PublicCourseSummary Course { get; set; } = new();

        /// <summary>Null when the course has no modules at all.</summary>
        public List<PublicModule>? Modules { get; set; }

        /// <summary>The flat lesson list, used only when there are no modules to group them under.</summary>
        public List<PublicLesson>? Lessons { get; set; }
    }
}
