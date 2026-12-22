
namespace CleanArchitecture.Core.Entites.Centers
{
    public class Center : BaseEntity
    {
        public Guid _CenterId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? PhoneNumber { get; set; }

        // Relations
        public List<Room> Rooms { get; set; } = new();

        public Center() { } // ef core ctor

        public Center(string name, Guid createdBy, string? address = null, string? phoneNumber = null)
        {
            _CenterId = Guid.NewGuid();
            Name = name;
            Address = address;
            PhoneNumber = phoneNumber;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
