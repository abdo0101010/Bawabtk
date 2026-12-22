using Ardalis.Specification;

namespace CleanArchitecture.Core.Entites.Users.Specefication
{
    /// <summary>The refresh tokens that are still alive for one user.</summary>
    public class ReadActiveRefreshTokensByUserIdSpecification : Specification<RefreshToken>
    {
        public ReadActiveRefreshTokensByUserIdSpecification(int userId)
        {
            Query.Where(t => t.UserId == userId && t.RevokedAt == null);
        }
    }
}
