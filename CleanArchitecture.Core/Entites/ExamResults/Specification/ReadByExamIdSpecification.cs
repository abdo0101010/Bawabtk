using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.ExamResults.Specification
{
    public class ReadByExamIdSpecification : Specification<ExamResult>
    {
        public ReadByExamIdSpecification(int examId)
        {
            Query.Where(r => r.ExamId == examId);
        }
    }
}
