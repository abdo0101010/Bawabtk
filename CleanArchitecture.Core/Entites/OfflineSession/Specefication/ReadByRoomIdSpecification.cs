using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.OfflineSession.Specefication
{
    /// <summary>The sessions that sit in one room, used before deleting the room.</summary>
    public class ReadByRoomIdSpecification : Specification<OfflineSession>
    {
        public ReadByRoomIdSpecification(int roomId)
        {
            Query.Where(s => s.RoomId == roomId);
        }
    }
}
