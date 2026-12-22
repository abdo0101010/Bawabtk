namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>
    /// Answers "may the caller touch this row?" for the ids that arrive in a request.
    /// </summary>
    public interface IAccessGuard
    {
        bool IsTeacher { get; }
        bool IsStudent { get; }
        bool IsParent { get; }
        Guid CallerId { get; }

        Task<bool> TeacherOwnsCourseAsync(Guid courseGuid);
        Task<bool> TeacherOwnsModuleAsync(Guid moduleGuid);
        Task<bool> TeacherOwnsLessonAsync(Guid lessonGuid);
        Task<bool> TeacherOwnsExamAsync(Guid examGuid);
        Task<bool> TeacherOwnsQuestionAsync(Guid questionGuid);
        Task<bool> TeacherOwnsOptionAsync(Guid optionGuid);
        Task<bool> TeacherOwnsResultAsync(Guid examResultGuid);

        Task<bool> StudentIsSelfAsync(Guid studentProfileGuid);
        Task<bool> StudentOwnsResultAsync(Guid examResultGuid);

        /// <summary>True when the calling student holds an active enrollment on the course.</summary>
        Task<bool> StudentEnrolledInCourseAsync(Guid courseGuid);

        /// <summary>Same check, starting from the lesson the request names.</summary>
        Task<bool> StudentEnrolledInLessonAsync(Guid lessonGuid);
        Task<bool> ParentIsSelfAsync(Guid parentProfileGuid);
        Task<bool> ParentOwnsChildAsync(Guid studentProfileGuid);

        bool IsSelfUser(Guid userId);
    }
}
