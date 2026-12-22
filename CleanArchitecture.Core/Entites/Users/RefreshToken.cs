
namespace CleanArchitecture.Core.Entites.Users
{
    public class RefreshToken : BaseEntity
    {
        public Guid _RefreshTokenId { get; set; }
        public int UserId { get; set; } // FK -> User.Id
        public string TokenHash { get; set; } = string.Empty;
        public DateTimeOffset ExpiresAt { get; set; }
        public DateTimeOffset? RevokedAt { get; set; }
        public string? CreatedByIp { get; set; }

        // Relations
        public User User { get; set; } = null!;

        public RefreshToken() { } // ef core ctor

        public RefreshToken(int userId, string tokenHash, DateTimeOffset expiresAt, Guid createdBy, string? createdByIp = null)
        {
            _RefreshTokenId = Guid.NewGuid();
            UserId = userId;
            TokenHash = tokenHash;
            ExpiresAt = expiresAt;
            CreatedByIp = createdByIp;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
