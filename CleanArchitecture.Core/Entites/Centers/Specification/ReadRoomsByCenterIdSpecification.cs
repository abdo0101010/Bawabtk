using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Centers.Specification
{
    public class ReadRoomsByCenterIdSpecification : Specification<Room>
    {
        public ReadRoomsByCenterIdSpecification(int centerId)
        {
            Query.Where(r => r.CenterId == centerId).Include(r => r.Center).OrderBy(r => r.Name);
        }
    }
}
