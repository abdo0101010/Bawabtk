using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Courses.Specification
{
    /// <summary>Every course one teacher owns.</summary>
    public class ReadByTeacherIdSpecification : Specification<Course>
    {
        public ReadByTeacherIdSpecification(int teacherId)
        {
            Query.Where(c => c.TeacherId == teacherId);
        }
    }
}
