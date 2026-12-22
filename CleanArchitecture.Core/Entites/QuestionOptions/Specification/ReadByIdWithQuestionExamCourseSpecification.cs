using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.QuestionOptions.Specification
{
    public class ReadByIdWithQuestionExamCourseSpecification
        : SingleResultSpecification<CleanArchitecture.Core.Entites.QuestionOption.QuestionOption>
    {
        public ReadByIdWithQuestionExamCourseSpecification(Guid optionId)
        {
            Query.Where(o => o._OptionId == optionId)
                 .Include(o => o.Question)
                     .ThenInclude(q => q.Exam)
                         .ThenInclude(e => e.Course);
        }
    }
}
