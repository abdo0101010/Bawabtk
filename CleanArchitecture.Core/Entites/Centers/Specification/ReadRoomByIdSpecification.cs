using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Centers.Specification
{
    public class ReadRoomByIdSpecification : SingleResultSpecification<Room>
    {
        public ReadRoomByIdSpecification(Guid roomId)
        {
            Query.Where(r => r._RoomId == roomId).Include(r => r.Center);
        }
    }
}
