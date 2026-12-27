using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.ExamResults.Specification
{
    public class ReadByStudentIdsSpecification : Specification<ExamResult>
    {
        public ReadByStudentIdsSpecification(int[] studentIds)
        {
            Query.Where(r => studentIds.Contains(r.StudentId))
                 .Include(r => r.Exam)
                 .ThenInclude(e => e.Course)
                 .OrderByDescending(r => r.SubmittedAt);
        }
    }
}
