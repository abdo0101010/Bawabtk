namespace CleanArchitecture.Core.Entites.Staff
{
    /// <summary>
    /// What an assistant is allowed to touch. Kept as an enum so a permission is a row, not a
    /// new role, and the same check works for every screen.
    /// </summary>
    public enum StaffScope
    {
        Courses = 1,
        Students = 2,
        Payments = 3,
        Exams = 4
    }

    /// <summary>How far a permission goes: nothing, reading, or changing.</summary>
    public enum StaffLevel
    {
        None = 0,
        Read = 1,
        Manage = 2
    }

    /// <summary>What kind of staff change the audit row records.</summary>
    public enum StaffAuditAction
    {
        Created = 1,
        PermissionsChanged = 2,
        Activated = 3,
        Deactivated = 4,
        Removed = 5,
        SettingsChanged = 6,
        PaymentChanged = 7
    }
}
