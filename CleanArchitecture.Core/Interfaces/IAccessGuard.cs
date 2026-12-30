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

        /// <summary>True when the caller created the center (centers have no teacher column).</summary>
        Task<bool> TeacherOwnsCenterAsync(Guid centerGuid);

        /// <summary>True when the caller created the center the room belongs to.</summary>
        Task<bool> TeacherOwnsRoomAsync(Guid roomGuid);

        /// <summary>True when the session's course belongs to the caller.</summary>
        Task<bool> TeacherOwnsSessionAsync(Guid sessionGuid);

        /// <summary>True when the assistant link is one of the caller's own.</summary>
        Task<bool> TeacherOwnsAssistantLinkAsync(Guid teacherAssistantGuid);

        /// <summary>True when the student is enrolled in one of the caller's courses.</summary>
        Task<bool> TeacherTeachesStudentAsync(Guid studentProfileGuid);
        Task<bool> ParentIsSelfAsync(Guid parentProfileGuid);
        Task<bool> ParentOwnsChildAsync(Guid studentProfileGuid);

        bool IsSelfUser(Guid userId);

        /// <summary>Maps a user id or a student-profile id to the user id that owns it.</summary>
        Task<Guid> ResolveUserIdAsync(Guid id);

        /// <summary>The caller's numeric User.Id, or 0 when the caller has no user row.</summary>
        Task<int> CallerUserIdAsync();

        /// <summary>
        /// The one permission check the team screen relies on: may this user do at least
        /// <paramref name="level"/> inside <paramref name="scope"/>. The owner always may, a
        /// teacher may on their own data, an assistant only when a permission row grants it.
        /// </summary>
        Task<bool> CanAsync(Guid userId, CleanArchitecture.Core.Entites.Staff.StaffScope scope, CleanArchitecture.Core.Entites.Staff.StaffLevel level);
    }
}
