using CleanArchitecture.Core.Entites.Payments;
using CleanArchitecture.Core.Entites.Staff;

namespace CleanArchitecture.Core.Interfaces
{
    /// <summary>One teacher as the admin list shows them.</summary>
    public class AdminTeacherResult
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsOwner { get; set; }

        /// <summary>The teacher's photo URL, or null so the panel keeps its placeholder.</summary>
        public string? PhotoUrl { get; set; }
        public int Courses { get; set; }
        public int Students { get; set; }
        public int Staff { get; set; }
        public decimal Revenue { get; set; }
    }

    /// <summary>The platform settings the admin may read and change.</summary>
    public class PlatformSettingsResult
    {
        public int SubscriptionDurationMonths { get; set; }
        public string RefundPolicyText { get; set; } = string.Empty;
        public string SupportEmail { get; set; } = string.Empty;
        public bool RegistrationsOpen { get; set; }
        public string PaymentMode { get; set; } = string.Empty;
    }

    public interface IAdminService
    {
        Task<List<AdminTeacherResult>> ListTeachersAsync();
        Task<AdminTeacherResult> SetTeacherActiveAsync(Guid actorUserId, Guid teacherUserId, bool active);
        Task<List<StaffMemberResult>> ListStaffAsync(int teacherUserId);
        Task<StaffMemberResult> SetStaffActiveAsync(Guid actorUserId, int teacherUserId, Guid staffUserId, bool active);
        Task<StaffMemberResult> SetStaffPermissionsAsync(Guid actorUserId, int teacherUserId, Guid staffUserId, List<StaffPermissionCommand> permissions);
        Task<List<StaffAuditResult>> ReadAuditAsync(int? teacherUserId);
        Task<PlatformSettingsResult> ReadSettingsAsync();
        Task<PlatformSettingsResult> SaveSettingsAsync(Guid actorUserId, PlatformSettingsResult settings);
        Task<List<TeacherPaymentRow>> ListPaymentsAsync(Guid? teacherUserId, string? status, DateTimeOffset? from, DateTimeOffset? to);
    }
}
