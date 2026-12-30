namespace CleanArchitecture.Core.Entites.Staff
{
    /// <summary>
    /// One line of the staff history: who changed whose access, what changed, and when.
    /// Written for every create, permission change and activate/deactivate.
    /// </summary>
    public class StaffAudit : BaseEntity
    {
        public Guid _StaffAuditId { get; set; }
        public int TeacherId { get; set; }     // FK -> User.Id of the teacher the change belongs to
        public int ActorUserId { get; set; }   // FK -> User.Id of whoever pressed the button
        public int TargetUserId { get; set; }  // FK -> User.Id of the staff member it happened to
        public StaffAuditAction Action { get; set; }
        public string Detail { get; set; } = string.Empty; // e.g. "Payments:Manage" or "deactivated"

        public StaffAudit() { } // ef core ctor

        public StaffAudit(int teacherId, int actorUserId, int targetUserId, StaffAuditAction action, string detail, Guid createdBy)
        {
            _StaffAuditId = Guid.NewGuid();
            TeacherId = teacherId;
            ActorUserId = actorUserId;
            TargetUserId = targetUserId;
            Action = action;
            Detail = detail;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
