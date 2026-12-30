using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Staff.Specification
{
    /// <summary>All permissions a staff user holds, used by the Can() check on every request.</summary>
    public class ReadStaffPermissionsByUserSpecification : Specification<StaffPermission>
    {
        public ReadStaffPermissionsByUserSpecification(int userId)
        {
            Query.Where(p => p.UserId == userId);
        }
    }
}
