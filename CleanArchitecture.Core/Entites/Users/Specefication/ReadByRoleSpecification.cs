using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Users.Specefication
{
    /// <summary>Accounts of one role, for a count that must not include the others.</summary>
    public class ReadByRoleSpecification : Specification<User>
    {
        public ReadByRoleSpecification(Enums.UserRole role)
        {
            Query.Where(u => u.Role == role);
        }
    }
}
