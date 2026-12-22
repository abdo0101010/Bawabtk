using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Student.Specefication
{
    /// <summary>The student row on its own, without any navigation, by its integer key.</summary>
    public class ReadStudentRowByIdSpecification : SingleResultSpecification<StudentProfile>
    {
        public ReadStudentRowByIdSpecification(int id)
        {
            Query.Where(s => s.Id == id);
        }
    }
}
