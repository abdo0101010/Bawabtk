using CleanArchitecture.Core.Entites.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class PaymentConfig : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.HasKey(p => p.Id);
            builder.HasIndex(p => p._PaymentId).IsUnique();
            builder.HasIndex(p => new { p.EnrollmentId, p.Status });

            builder.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            builder.Property(p => p.Currency).IsRequired().HasMaxLength(3);
            builder.Property(p => p.Provider).HasMaxLength(50);
            builder.Property(p => p.ProviderReference).HasMaxLength(100);
            builder.Property(p => p.PaymentUrl).HasMaxLength(300);
            builder.Property(p => p.FailureReason).HasMaxLength(300);

            builder.HasOne(p => p.Enrollment)
                   .WithMany(e => e.Payments)
                   .HasForeignKey(p => p.EnrollmentId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
