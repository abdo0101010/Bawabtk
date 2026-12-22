using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Users.Specefication
{
    public class ReadByIdWithProfilesSpecification : SingleResultSpecification<User>
    {
        public ReadByIdWithProfilesSpecification(int id)
        {
            Query.Where(u => u.Id == id)
                 .Include(u => u.StudentProfile)
                 .Include(u => u.ParentProfile);
        }
    }
}
