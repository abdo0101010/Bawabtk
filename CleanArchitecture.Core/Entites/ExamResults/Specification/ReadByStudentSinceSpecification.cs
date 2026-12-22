using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.ExamResults.Specification
{
    public class ReadByStudentSinceSpecification : Specification<ExamResult>
    {
        public ReadByStudentSinceSpecification(int studentId, DateTimeOffset since)
        {
            Query.Where(r => r.StudentId == studentId && r.SubmittedAt >= since)
                 .Include(r => r.Exam);
        }
    }
}
