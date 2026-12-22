using CleanArchitecture.Core.Entites.Progress;

namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>What the student's player sends while watching a lesson.</summary>
    public class LessonProgressUpdate
    {
        public bool IsCompleted { get; set; }
        public int LastPositionSeconds { get; set; }
        public string? Notes { get; set; }
    }

    public interface IProgressService
    {
        /// <summary>Writes the student's own progress on one lesson (insert or update).</summary>
        Task<LessonProgressResult> SaveAsync(Guid studentProfileGuid, Guid lessonGuid, LessonProgressUpdate request);

        /// <summary>The student's own progress on one lesson.</summary>
        Task<LessonProgressResult> ReadLessonAsync(Guid studentProfileGuid, Guid lessonGuid);

        /// <summary>The student's progress across a whole course, with the counters.</summary>
        Task<CourseProgressResult> ReadCourseAsync(Guid studentProfileGuid, Guid courseGuid);

        /// <summary>Every enrolled student's progress on a course, for the teacher.</summary>
        Task<List<StudentCourseProgressResult>> ReadCourseStudentsAsync(Guid courseGuid);
    }
}
