using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Users.Specefication
{
    /// <summary>Users by their numeric ids, for names on a list that came from another table.</summary>
    public class ReadByIdsSpecification : Specification<User>
    {
        public ReadByIdsSpecification(int[] ids)
        {
            Query.Where(u => ids.Contains(u.Id));
        }
    }
}
