using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Users.Specefication
{
    /// <summary>
    /// A user with his student / parent profile, needed to build the token claims.
    /// The value comes from the access token, where the login endpoint writes the student or
    /// parent profile id (and the user id only for teachers), so all three are matched.
    /// </summary>
    public class ReadByGuidWithProfilesSpecification : SingleResultSpecification<User>
    {
        public ReadByGuidWithProfilesSpecification(Guid callerId)
        {
            Query.Where(u => u._UserId == callerId
                          || (u.StudentProfile != null && u.StudentProfile._StudentProfileId == callerId)
                          || (u.ParentProfile != null && u.ParentProfile._ParentProfileId == callerId))
                 .Include(u => u.StudentProfile)
                 .Include(u => u.ParentProfile);
        }
    }
}
