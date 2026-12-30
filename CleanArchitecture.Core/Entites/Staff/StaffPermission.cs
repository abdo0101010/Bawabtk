namespace CleanArchitecture.Core.Entites.Staff
{
    /// <summary>
    /// One permission row: this staff user may do this much (Level) inside this area (Scope)
    /// for this teacher. No row means no access, so a brand new assistant starts locked out.
    /// </summary>
    public class StaffPermission : BaseEntity
    {
        public Guid _StaffPermissionId { get; set; }
        public int TeacherId { get; set; }   // FK -> User.Id of the teacher who owns the data
        public int UserId { get; set; }      // FK -> User.Id of the assistant
        public StaffScope Scope { get; set; }
        public StaffLevel Level { get; set; }

        public StaffPermission() { } // ef core ctor

        public StaffPermission(int teacherId, int userId, StaffScope scope, StaffLevel level, Guid createdBy)
        {
            _StaffPermissionId = Guid.NewGuid();
            TeacherId = teacherId;
            UserId = userId;
            Scope = scope;
            Level = level;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }

        /// <summary>Raises or lowers this permission, and records who did it.</summary>
        public void SetLevel(StaffLevel level, Guid modifiedBy)
        {
            Level = level;
            ModifiedBy = modifiedBy;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
