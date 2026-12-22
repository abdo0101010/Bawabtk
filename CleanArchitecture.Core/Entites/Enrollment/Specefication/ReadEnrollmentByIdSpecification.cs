using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Enrollment.Specefication
{
    public class ReadEnrollmentByIdSpecification : SingleResultSpecification<Enrollment>
    {
        public ReadEnrollmentByIdSpecification(int id)
        {
            Query.Where(e => e.Id == id).Include(e => e.Course);
        }
    }
}
