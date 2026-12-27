
namespace CleanArchitecture.Core.Entites.Users
{
    public class PasswordResetToken : BaseEntity
    {
        public Guid _PasswordResetTokenId { get; set; }
        public int UserId { get; set; } // FK -> User.Id
        public string TokenHash { get; set; } = string.Empty;
        public DateTimeOffset ExpiresAt { get; set; }
        public DateTimeOffset? UsedAt { get; set; }

        /// <summary>How many wrong codes were tried against this one code.</summary>
        public int AttemptCount { get; set; }

        // Relations
        public User User { get; set; } = null!;

        public PasswordResetToken() { } // ef core ctor

        public PasswordResetToken(int userId, string tokenHash, DateTimeOffset expiresAt, Guid createdBy)
        {
            _PasswordResetTokenId = Guid.NewGuid();
            UserId = userId;
            TokenHash = tokenHash;
            ExpiresAt = expiresAt;
            CreatedBy = createdBy;
            CreatedOn = DateTimeOffset.Now;
            ModifiedBy = Guid.Empty;
            ModifiedOn = DateTimeOffset.Now;
        }
    }
}
