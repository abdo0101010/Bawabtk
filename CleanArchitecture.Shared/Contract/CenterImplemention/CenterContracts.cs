namespace CleanArchitecture.Shared.Contract.CenterImplemention
{
    public class CenterOperationContract
    {
        public string Name { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? PhoneNumber { get; set; }
    }

    public class RoomOperationContract
    {
        public string Name { get; set; } = string.Empty;
        public int? Capacity { get; set; }
    }

    public class SessionLocationOperationContract
    {
        public Guid CenterId { get; set; }
        public Guid RoomId { get; set; }
    }

    public class AssistantOperationContract
    {
        /// <summary>Assign an existing assistant account.</summary>
        public Guid? AssistantUserId { get; set; }

        /// <summary>Or create a new assistant account with these fields.</summary>
        public string? FullName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
    }
}
