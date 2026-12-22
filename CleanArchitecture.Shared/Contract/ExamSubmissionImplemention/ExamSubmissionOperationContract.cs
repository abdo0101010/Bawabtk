namespace CleanArchitecture.Shared.Contract.ExamSubmissionImplemention
{
    public class ExamSubmissionOperationContract
    {
        public Guid ExamId { get; set; }
        public Guid StudentId { get; set; }
        public List<ExamSubmissionAnswerOperationContract> Answers { get; set; } = new();
    }

    public class ExamSubmissionAnswerOperationContract
    {
        public Guid QuestionId { get; set; }
        public Guid? SelectedOptionId { get; set; }
    }
}
