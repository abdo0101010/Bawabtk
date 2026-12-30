using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Staff.Specification
{
    /// <summary>The staff history of one teacher, newest first.</summary>
    public class ReadStaffAuditsByTeacherSpecification : Specification<StaffAudit>
    {
        public ReadStaffAuditsByTeacherSpecification(int teacherId)
        {
            Query.Where(a => a.TeacherId == teacherId)
                 .OrderByDescending(a => a.CreatedOn);
        }
    }
}
