using System.Text.Json.Serialization;

namespace CleanArchitecture.Core.Entites.Courses.Results
{
    /// <summary>
    /// The answer to "can a visitor watch the preview of this course?". Available is false with a
    /// reason the screen can explain, instead of an error the visitor cannot act on.
    /// </summary>
    public class PreviewLink
    {
        public bool Available { get; set; }

        /// <summary>no_preview_lesson, external_link, no_uploaded_video or course_not_found.</summary>
        public string? Reason { get; set; }

        /// <summary>An Arabic sentence the screen can show as it is.</summary>
        public string Message { get; set; } = string.Empty;

        public string LessonTitle { get; set; } = string.Empty;
        public string ModuleTitle { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }

        /// <summary>A signed address that stops working when it expires. Never the storage path.</summary>
        public string? StreamUrl { get; set; }

        public DateTimeOffset? ExpiresAt { get; set; }
        public int ExpiresInSeconds { get; set; }

        /// <summary>
        /// The value the caller must also carry in the preview cookie. It stays out of the JSON:
        /// the browser gets it as a cookie, so copying the address alone is not enough.
        /// </summary>
        [JsonIgnore]
        public string? SessionId { get; set; }
    }

    /// <summary>One media file a verified preview token points at.</summary>
    public class PreviewMediaFile
    {
        public string FullPath { get; set; } = string.Empty;
        public string ContentType { get; set; } = "video/mp4";
        public long SizeBytes { get; set; }
    }

    /// <summary>What checking a preview address produced: a file, or why it was refused.</summary>
    public class PreviewStreamOutcome
    {
        public PreviewMediaFile? File { get; set; }

        /// <summary>Null when the file is there; "expired" or "invalid" otherwise.</summary>
        public string? Failure { get; set; }
    }
}
