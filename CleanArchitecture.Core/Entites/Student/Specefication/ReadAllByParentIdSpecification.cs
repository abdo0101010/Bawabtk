using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Student.Specefication
{
    public class ReadAllByParentIdSpecification : Specification<StudentProfile>
    {
        public ReadAllByParentIdSpecification(Guid parentProfileId)
        {
            Query.Where(s => s.Parent._ParentProfileId == parentProfileId)
                 .Include(s => s.User)
                 .OrderBy(s => s.CreatedOn);
        }
    }
}
