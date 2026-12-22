using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Question.Specification
{
    public class ReadByIdWithExamCourseSpecification : SingleResultSpecification<Question>
    {
        public ReadByIdWithExamCourseSpecification(Guid questionId)
        {
            Query.Where(q => q._QuestionId == questionId)
                 .Include(q => q.Exam)
                     .ThenInclude(e => e.Course);
        }
    }
}
