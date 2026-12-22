using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Exams.Specification
{
    public class ReadByIdWithQuestionsSpecification : SingleResultSpecification<Exam>
    {
        public ReadByIdWithQuestionsSpecification(Guid examId)
        {
            Query.Where(e => e._ExamId == examId)
                 .Include(e => e.Questions)
                     .ThenInclude(q => q.Options)
                 .Include(e => e.Course)
                     .ThenInclude(c => c.Teacher);
        }
    }
}
