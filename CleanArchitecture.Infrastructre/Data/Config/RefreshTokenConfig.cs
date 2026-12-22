using CleanArchitecture.Core.Entites.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class RefreshTokenConfig : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.HasKey(t => t.Id);
            builder.HasIndex(t => t._RefreshTokenId).IsUnique();
            builder.HasIndex(t => t.TokenHash);
            builder.HasIndex(t => t.UserId);

            builder.Property(t => t.TokenHash).IsRequired().HasMaxLength(200);
            builder.Property(t => t.CreatedByIp).HasMaxLength(50);

            builder.HasOne(t => t.User)
                   .WithMany()
                   .HasForeignKey(t => t.UserId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
