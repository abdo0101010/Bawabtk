namespace CleanArchitecture.Core.Entites.Centers
{
    public class CenterResult
    {
        public Guid CenterId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? PhoneNumber { get; set; }
        public int RoomsCount { get; set; }
    }

    public class RoomResult
    {
        public Guid RoomId { get; set; }
        public Guid CenterId { get; set; }
        public string CenterName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int? Capacity { get; set; }
    }

    public class AssistantResult
    {
        public Guid TeacherAssistantId { get; set; }
        public Guid AssistantUserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? Email { get; set; }
        public bool IsActive { get; set; }
        public DateTimeOffset AddedAt { get; set; }
    }
}
