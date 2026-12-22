using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.ExamResults.Specification
{
    public class ReadByIdWithExamCourseAndStudentSpecification : SingleResultSpecification<ExamResult>
    {
        public ReadByIdWithExamCourseAndStudentSpecification(Guid examResultId)
        {
            Query.Where(r => r._ExamResultId == examResultId)
                 .Include(r => r.Exam)
                     .ThenInclude(e => e.Course)
                 .Include(r => r.Student);
        }
    }
}
