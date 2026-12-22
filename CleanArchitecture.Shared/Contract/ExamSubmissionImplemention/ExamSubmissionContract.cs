namespace CleanArchitecture.Shared.Contract.ExamSubmissionImplemention
{
    public class ExamSubmissionContract
    {
        public Guid ExamAttemptId { get; set; }
        public Guid ExamResultId { get; set; }
        public decimal Score { get; set; }
        public decimal MaxScore { get; set; }
        public decimal PassingScore { get; set; }
        public bool Passed { get; set; }
        public int TotalQuestions { get; set; }
        public int CorrectAnswers { get; set; }
        public int AttemptNumber { get; set; }
        public int AttemptsAllowed { get; set; }
        public List<ExamSubmissionAnswerContract> Answers { get; set; } = new();
    }

    public class ExamSubmissionAnswerContract
    {
        public Guid QuestionId { get; set; }
        public Guid? SelectedOptionId { get; set; }
        public bool IsCorrect { get; set; }
        public decimal PointsAwarded { get; set; }
    }
}
