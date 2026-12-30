using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Staff.Specification
{
    /// <summary>One staff member's permission in one area, used when granting or lowering it.</summary>
    public class ReadStaffPermissionSpecification : SingleResultSpecification<StaffPermission>
    {
        public ReadStaffPermissionSpecification(int teacherId, int userId, StaffScope scope)
        {
            Query.Where(p => p.TeacherId == teacherId && p.UserId == userId && p.Scope == scope);
        }
    }
}
