namespace CleanArchitecture.Shared.Contract.CourseLessonImplemention
{
    public class CourseLessonOperationContract
    {
        public Guid ModuleId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? VideoUrl { get; set; }
        public string? PdfUrl { get; set; }
        public int DurationInMinutes { get; set; }
        /// <summary>The real length in seconds. When sent, the minutes column becomes its ceiling.</summary>
        public int DurationSeconds { get; set; }
        public int SortOrder { get; set; }
        public bool IsFreePreview
        {
            get; set;
        }
    }
}
