using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.ExamResults.Specification
{
    public class ReadByExamAndStudentSpecification : Specification<ExamResult>
    {
        public ReadByExamAndStudentSpecification(int examId, int studentId)
        {
            Query.Where(r => r.ExamId == examId && r.StudentId == studentId);
        }
    }
}
