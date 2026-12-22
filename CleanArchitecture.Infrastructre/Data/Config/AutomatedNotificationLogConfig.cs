using CleanArchitecture.Core.Entites;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class AutomatedNotificationLogConfig : IEntityTypeConfiguration<AutomatedNotificationLog>
    {
        public void Configure(EntityTypeBuilder<AutomatedNotificationLog> builder)
        {
            builder.HasKey(n => n.Id);
            builder.HasIndex(n => n._NotificationLogId).IsUnique();
            builder.HasIndex(n => new { n.StudentId, n.NotificationType });
            builder.HasIndex(n => n.ReferenceEntityId);

            builder.Property(n => n.RecipientPhone).IsRequired().HasMaxLength(20);
            builder.Property(n => n.ErrorMessage).HasMaxLength(300);

            builder.HasOne(n => n.Student)
                   .WithMany(sp => sp.NotificationLogs)
                   .HasForeignKey(n => n.StudentId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
