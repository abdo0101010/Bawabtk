using CleanArchitecture.Core.Entites.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class PasswordResetTokenConfig : IEntityTypeConfiguration<PasswordResetToken>
    {
        public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
        {
            builder.HasKey(t => t.Id);
            builder.HasIndex(t => t._PasswordResetTokenId).IsUnique();
            builder.HasIndex(t => t.TokenHash);
            builder.HasIndex(t => t.UserId);

            builder.Property(t => t.TokenHash).IsRequired().HasMaxLength(200);

            builder.HasOne(t => t.User)
                   .WithMany()
                   .HasForeignKey(t => t.UserId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
