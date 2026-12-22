using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Centers.Specification
{
    public class ReadAllCentersSpecification : Specification<Center>
    {
        public ReadAllCentersSpecification()
        {
            Query.Include(c => c.Rooms).OrderBy(c => c.Name);
        }
    }
}
