using static CleanArchitecture.Core.Entites.Enums;

namespace CleanArchitecture.Core.Entites.Exams
{
    public class ExamAttempt : BaseEntity
    {
        public Guid _ExamAttemptId { get; set; }
        public int ExamId { get; set; }    // FK -> Exam.Id
        public int StudentId { get; set; } // FK -> StudentProfile.Id
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset? SubmittedAt { get; set; }
        public AttemptStatus Status { get; set; }
        public decimal Score { get; set; }

        // Relations
        public Exam Exam { get; set; } = null!;
        public CleanArchitecture.Core.Entites.Student.StudentProfile Student { get; set; } = null!;
        public List<CleanArchitecture.Core.Entites.StudentAnswers.StudentAnswer> Answers { get; set; } = new();

        public ExamAttempt() { } // ef core ctor

        public ExamAttempt(int examId, int studentId, Guid createdBy)
        {
            _ExamAttemptId = Guid.NewGuid();
            ExamId = examId;
            StudentId = studentId;
            StartedAt = DateTimeOffset.Now;
            Status = AttemptStatus.InProgress;
            Score = 0;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
