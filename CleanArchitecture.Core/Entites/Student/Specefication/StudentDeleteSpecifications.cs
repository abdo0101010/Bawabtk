using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Student.Specefication
{
    /// <summary>
    /// The rows that point at a student, used when the student is deleted. Each one is a separate
    /// specification because the database restricts deleting a student that still has rows against him.
    /// </summary>
    public class StudentAttendanceSpecification : Specification<AttendanceRecord.AttendanceRecord>
    {
        public StudentAttendanceSpecification(int studentId) => Query.Where(a => a.StudentId == studentId);
    }

    public class StudentLessonProgressSpecification : Specification<Progress.LessonProgress>
    {
        public StudentLessonProgressSpecification(int studentId) => Query.Where(p => p.StudentId == studentId);
    }

    public class StudentExamAttemptSpecification : Specification<Exams.ExamAttempt>
    {
        public StudentExamAttemptSpecification(int studentId) => Query.Where(a => a.StudentId == studentId);
    }

    public class StudentExamResultSpecification : Specification<ExamResults.ExamResult>
    {
        public StudentExamResultSpecification(int studentId) => Query.Where(r => r.StudentId == studentId);
    }

    public class StudentEnrollmentSpecification : Specification<Enrollment.Enrollment>
    {
        public StudentEnrollmentSpecification(int studentId) => Query.Where(e => e.StudentId == studentId);
    }

    public class StudentNotificationSpecification : Specification<AutomatedNotificationLog>
    {
        public StudentNotificationSpecification(int studentId) => Query.Where(n => n.StudentId == studentId);
    }

    public class UserRefreshTokenSpecification : Specification<Users.RefreshToken>
    {
        public UserRefreshTokenSpecification(int userId) => Query.Where(t => t.UserId == userId);
    }

    public class UserPasswordResetTokenSpecification : Specification<Users.PasswordResetToken>
    {
        public UserPasswordResetTokenSpecification(int userId) => Query.Where(t => t.UserId == userId);
    }

    /// <summary>Finds a user row by its database id (the student profile only stores the int id).</summary>
    public class ReadUserByIntIdSpecification : Specification<Users.User>
    {
        public ReadUserByIntIdSpecification(int userId) => Query.Where(u => u.Id == userId);
    }

    /// <summary>Finds a parent profile by its database id (the student profile only stores the int id).</summary>
    public class ReadParentByIntIdSpecification : Specification<ParentsProfile.ParentProfile>
    {
        public ReadParentByIntIdSpecification(int parentId) => Query.Where(p => p.Id == parentId);
    }

    /// <summary>Students still attached to a parent, used to decide whether the parent row is now orphaned.</summary>
    public class StudentsByParentSpecification : Specification<StudentProfile>
    {
        public StudentsByParentSpecification(int parentId) => Query.Where(s => s.ParentId == parentId);
    }
}
