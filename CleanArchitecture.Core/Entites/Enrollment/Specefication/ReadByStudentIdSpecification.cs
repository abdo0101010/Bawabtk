using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Enrollment.Specefication
{
    /// <summary>Every enrollment of one student whatever its status, with the course.</summary>
    public class ReadByStudentIdSpecification : Specification<Enrollment>
    {
        public ReadByStudentIdSpecification(int studentId)
        {
            Query.Where(e => e.StudentId == studentId)
                 .Include(e => e.Course)
                 .OrderByDescending(e => e.CreatedOn);
        }
    }
}
