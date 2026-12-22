
namespace CleanArchitecture.Core.Entites.Centers
{
    public class Room : BaseEntity
    {
        public Guid _RoomId { get; set; }
        public int CenterId { get; set; } // FK -> Center.Id
        public string Name { get; set; } = string.Empty;
        public int? Capacity { get; set; }

        // Relations
        public Center Center { get; set; } = null!;

        public Room() { } // ef core ctor

        public Room(int centerId, string name, Guid createdBy, int? capacity = null)
        {
            _RoomId = Guid.NewGuid();
            CenterId = centerId;
            Name = name;
            Capacity = capacity;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
