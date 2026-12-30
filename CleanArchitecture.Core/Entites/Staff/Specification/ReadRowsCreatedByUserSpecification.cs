using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Staff.Specification
{
    /// <summary>
    /// Rows a staff member created or last touched. Used only to decide whether an account
    /// still has history behind it, so a removal cannot orphan data.
    /// </summary>
    public class ReadRowsCreatedByUserSpecification<T> : Specification<T> where T : BaseEntity
    {
        public ReadRowsCreatedByUserSpecification(Guid userId)
        {
            Query.Where(row => row.CreatedBy == userId || row.ModifiedBy == userId);
        }
    }
}
