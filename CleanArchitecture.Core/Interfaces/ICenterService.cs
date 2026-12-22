using CleanArchitecture.Core.Entites.Centers;

namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>What a center edit carries.</summary>
    public class CenterUpdate
    {
        public string Name { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? PhoneNumber { get; set; }
    }

    public class RoomUpdate
    {
        public string Name { get; set; } = string.Empty;
        public int? Capacity { get; set; }
    }

    /// <summary>Either an existing assistant user, or the fields of a new one.</summary>
    public class AssistantAssignment
    {
        public Guid? AssistantUserId { get; set; }
        public string? FullName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
    }

    public interface ICenterService
    {
        Task<List<CenterResult>> ReadCentersAsync();
        Task<CenterResult> ReadCenterAsync(Guid centerId);
        Task<CenterResult> CreateCenterAsync(Guid callerUserGuid, CenterUpdate request);
        Task<CenterResult> UpdateCenterAsync(Guid callerUserGuid, Guid centerId, CenterUpdate request);
        Task DeleteCenterAsync(Guid callerUserGuid, Guid centerId);

        Task<List<RoomResult>> ReadRoomsAsync(Guid centerId);
        Task<RoomResult> CreateRoomAsync(Guid callerUserGuid, Guid centerId, RoomUpdate request);
        Task<RoomResult> UpdateRoomAsync(Guid callerUserGuid, Guid roomId, RoomUpdate request);
        Task DeleteRoomAsync(Guid callerUserGuid, Guid roomId);

        Task LinkSessionLocationAsync(Guid callerUserGuid, Guid sessionId, Guid centerId, Guid roomId);

        Task<List<AssistantResult>> ReadAssistantsAsync(Guid callerUserGuid);
        Task<AssistantResult> AssignAssistantAsync(Guid callerUserGuid, AssistantAssignment request);
        Task RemoveAssistantAsync(Guid callerUserGuid, Guid teacherAssistantId);
    }
}
