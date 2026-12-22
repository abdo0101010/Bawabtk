using CleanArchitecture.Core.Entites.CourseLessons;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class LessonAttachmentConfig : IEntityTypeConfiguration<LessonAttachment>
    {
        public void Configure(EntityTypeBuilder<LessonAttachment> builder)
        {
            builder.HasKey(a => a.Id);
            builder.HasIndex(a => a._LessonAttachmentId).IsUnique();
            builder.HasIndex(a => a.LessonId);

            builder.Property(a => a.FileName).IsRequired().HasMaxLength(260);
            builder.Property(a => a.MimeType).HasMaxLength(100);
            builder.Property(a => a.StoragePath).IsRequired().HasMaxLength(500);

            builder.HasOne(a => a.Lesson)
                   .WithMany(l => l.Attachments)
                   .HasForeignKey(a => a.LessonId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
