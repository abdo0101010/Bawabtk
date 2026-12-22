using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Users.Specefication
{
    public class ReadRefreshTokenByHashSpecification : SingleResultSpecification<RefreshToken>
    {
        public ReadRefreshTokenByHashSpecification(string tokenHash)
        {
            Query.Where(t => t.TokenHash == tokenHash);
        }
    }
}
