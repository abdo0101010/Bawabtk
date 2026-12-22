namespace CleanArchitecture.Core.Entites.Progress
{
    /// <summary>One student's progress on one lesson.</summary>
    public class LessonProgressResult
    {
        public Guid LessonId { get; set; }
        public bool IsCompleted { get; set; }
        public int LastPositionSeconds { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
        public string? Notes { get; set; }
        public DateTimeOffset? UpdatedAt { get; set; }
    }

    /// <summary>One lesson row inside the course progress page.</summary>
    public class CourseLessonProgressItem
    {
        public Guid LessonId { get; set; }
        public Guid ModuleId { get; set; }
        public string ModuleTitle { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int DurationInMinutes { get; set; }
        public int SortOrder { get; set; }
        public bool IsFreePreview { get; set; }
        public bool IsCompleted { get; set; }
        public int LastPositionSeconds { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
    }

    /// <summary>What the student's course page needs: every lesson plus the counters.</summary>
    public class CourseProgressResult
    {
        public Guid CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public int TotalLessons { get; set; }
        public int CompletedLessons { get; set; }
        public int Percent { get; set; }
        public List<CourseLessonProgressItem> Lessons { get; set; } = new();
    }

    /// <summary>One student's row on the teacher's course progress page.</summary>
    public class StudentCourseProgressResult
    {
        public Guid StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public int TotalLessons { get; set; }
        public int CompletedLessons { get; set; }
        public int Percent { get; set; }
        public DateTimeOffset? LastActivityAt { get; set; }
    }
}
