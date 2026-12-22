using CleanArchitecture.Core.Entites.Subscriptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class SubscriptionPeriodConfig : IEntityTypeConfiguration<SubscriptionPeriod>
    {
        public void Configure(EntityTypeBuilder<SubscriptionPeriod> builder)
        {
            builder.HasKey(sp => sp.Id);
            builder.HasIndex(sp => sp._SubscriptionPeriodId).IsUnique();
            builder.HasIndex(sp => new { sp.EnrollmentId, sp.Status });

            builder.Property(sp => sp.Price).HasColumnType("decimal(18,2)");

            builder.HasOne(sp => sp.Enrollment)
                   .WithMany(e => e.SubscriptionPeriods)
                   .HasForeignKey(sp => sp.EnrollmentId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
