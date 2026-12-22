using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Users.Specefication
{
    /// <summary>The user row on its own, without the profiles.</summary>
    public class ReadUserRowByIdSpecification : SingleResultSpecification<User>
    {
        public ReadUserRowByIdSpecification(int id)
        {
            Query.Where(u => u.Id == id);
        }
    }
}
