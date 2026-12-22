
namespace CleanArchitecture.Core.Entites.Progress
{
    public class LessonProgress : BaseEntity
    {
        public Guid _LessonProgressId { get; set; }
        public int StudentId { get; set; } // FK -> StudentProfile.Id
        public int LessonId { get; set; }  // FK -> CourseLesson.Id
        public bool IsCompleted { get; set; }
        public int LastPositionSeconds { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
        public string? Notes { get; set; }

        // Relations
        public CleanArchitecture.Core.Entites.Student.StudentProfile Student { get; set; } = null!;
        public CleanArchitecture.Core.Entites.CourseLessons.CourseLesson Lesson { get; set; } = null!;

        public LessonProgress() { } // ef core ctor

        public LessonProgress(int studentId, int lessonId, Guid createdBy)
        {
            _LessonProgressId = Guid.NewGuid();
            StudentId = studentId;
            LessonId = lessonId;
            IsCompleted = false;
            LastPositionSeconds = 0;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
