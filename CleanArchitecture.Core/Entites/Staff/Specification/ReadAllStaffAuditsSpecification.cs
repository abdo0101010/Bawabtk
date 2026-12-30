using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Staff.Specification
{
    /// <summary>Every audit row across every teacher, newest first, for the admin panel.</summary>
    public class ReadAllStaffAuditsSpecification : Specification<StaffAudit>
    {
        public ReadAllStaffAuditsSpecification()
        {
            Query.OrderByDescending(a => a.CreatedOn);
        }
    }
}
