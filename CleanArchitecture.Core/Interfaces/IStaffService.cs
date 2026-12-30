using CleanArchitecture.Core.Entites.Staff;

namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>One staff member as the team screen shows them.</summary>
    public class StaffMemberResult
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsOwner { get; set; }
        public List<StaffPermissionResult> Permissions { get; set; } = new();
    }

    /// <summary>One permission of one staff member.</summary>
    public class StaffPermissionResult
    {
        public string Scope { get; set; } = string.Empty;
        public string Level { get; set; } = string.Empty;
    }

    /// <summary>One line of the staff history.</summary>
    public class StaffAuditResult
    {
        public DateTimeOffset CreatedOn { get; set; }
        public string Action { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public int ActorUserId { get; set; }
        public int TargetUserId { get; set; }
        public string ActorName { get; set; } = string.Empty;
        public string TargetName { get; set; } = string.Empty;
    }

    /// <summary>What the team screen sends to create a staff member.</summary>
    public class CreateStaffCommand
    {
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>One permission to grant; anything not sent is left as it is.</summary>
    public class StaffPermissionCommand
    {
        public StaffScope Scope { get; set; }
        public StaffLevel Level { get; set; }
    }

    /// <summary>What happened when the teacher asked to remove a staff member.</summary>
    public class StaffRemoveResult
    {
        public bool Removed { get; set; }
        public bool DeactivatedInstead { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public interface IStaffService
    {
        Task<List<StaffMemberResult>> ListAsync(int teacherUserId);
        Task<StaffMemberResult> CreateAsync(int teacherUserId, Guid actorUserId, CreateStaffCommand command);
        Task<StaffMemberResult> SetPermissionsAsync(int teacherUserId, Guid actorUserId, Guid staffUserId, List<StaffPermissionCommand> permissions);
        Task<StaffMemberResult> SetActiveAsync(int teacherUserId, Guid actorUserId, Guid staffUserId, bool active);
        Task<List<StaffAuditResult>> ReadAuditAsync(int teacherUserId);
        Task<StaffRemoveResult> RemoveAsync(int teacherUserId, Guid actorUserId, Guid staffUserId);
    }
}
