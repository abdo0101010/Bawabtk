
using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.StudentAnswers.Specefication
{
    public class ReadSpecefication:Specification<StudentAnswer>
    {
        public ReadSpecefication()
        {
            Query.Where(sa => sa.IsCorrect == false)
                 .Include(sa => sa.ExamResult)
                 .Include(sa => sa.Question)
                 .Include(sa => sa.SelectedOption);
        }
    }
}
