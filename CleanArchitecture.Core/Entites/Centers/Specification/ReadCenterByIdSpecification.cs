using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Centers.Specification
{
    public class ReadCenterByIdSpecification : SingleResultSpecification<Center>
    {
        public ReadCenterByIdSpecification(Guid centerId)
        {
            Query.Where(c => c._CenterId == centerId).Include(c => c.Rooms);
        }
    }
}
