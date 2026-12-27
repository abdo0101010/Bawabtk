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
    }
}
