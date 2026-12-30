using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Staff.Specification
{
    /// <summary>Every permission row of one teacher, so the staff list can show all of them at once.</summary>
    public class ReadStaffPermissionsByTeacherSpecification : Specification<StaffPermission>
    {
        public ReadStaffPermissionsByTeacherSpecification(int teacherId)
        {
            Query.Where(p => p.TeacherId == teacherId);
        }
    }
}
