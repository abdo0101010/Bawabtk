using CleanArchitecture.Core.Entites.Progress;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class LessonProgressConfig : IEntityTypeConfiguration<LessonProgress>
    {
        public void Configure(EntityTypeBuilder<LessonProgress> builder)
        {
            builder.HasKey(lp => lp.Id);
            builder.HasIndex(lp => lp._LessonProgressId).IsUnique();
            builder.HasIndex(lp => new { lp.StudentId, lp.LessonId }).IsUnique();

            builder.Property(lp => lp.Notes).HasMaxLength(2000);

            builder.HasOne(lp => lp.Student)
                   .WithMany()
                   .HasForeignKey(lp => lp.StudentId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(lp => lp.Lesson)
                   .WithMany()
                   .HasForeignKey(lp => lp.LessonId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
