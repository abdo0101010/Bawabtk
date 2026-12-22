namespace Bawabtk.REPR.EndPoints.Exam.Submit
{
    public class ExamSubmitRequest
    {
        public Guid ExamId { get; set; }
        public Guid StudentId { get; set; }
        public List<ExamSubmitAnswerRequest> Answers { get; set; } = new();
    }

    public class ExamSubmitAnswerRequest
    {
        public Guid QuestionId { get; set; }
        public Guid? SelectedOptionId { get; set; }
    }
}
