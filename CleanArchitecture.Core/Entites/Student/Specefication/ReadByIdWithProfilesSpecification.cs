using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Student.Specefication
{
    /// <summary>A student row by its integer key, with his user row and his guardian.</summary>
    public class ReadByIdWithProfilesSpecification : SingleResultSpecification<StudentProfile>
    {
        public ReadByIdWithProfilesSpecification(int id)
        {
            Query.Where(s => s.Id == id)
                 .Include(s => s.User)
                 .Include(s => s.Parent);
        }
    }
}
