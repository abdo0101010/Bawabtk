using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Users.Specefication
{
    public class ReadPasswordResetTokenByHashSpecification : SingleResultSpecification<PasswordResetToken>
    {
        public ReadPasswordResetTokenByHashSpecification(string tokenHash)
        {
            Query.Where(t => t.TokenHash == tokenHash).Include(t => t.User);
        }
    }
}
