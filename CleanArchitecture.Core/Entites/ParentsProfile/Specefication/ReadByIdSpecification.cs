using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.ParentsProfile.Specefication
{
    public class ReadByIdSpecification : SingleResultSpecification<ParentProfile>
    {
        public ReadByIdSpecification(int id)
        {
            Query.Where(p => p.Id == id);
        }
    }
}
