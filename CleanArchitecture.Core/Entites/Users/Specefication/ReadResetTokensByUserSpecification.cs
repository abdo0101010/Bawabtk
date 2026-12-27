using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Users.Specefication
{
    /// <summary>Every reset token of one account, newest first: used for the cooldown and the attempt cap.</summary>
    public class ReadResetTokensByUserSpecification : Specification<PasswordResetToken>
    {
        public ReadResetTokensByUserSpecification(int userId)
        {
            Query.Where(t => t.UserId == userId)
                 .OrderByDescending(t => t.CreatedOn);
        }
    }
}
