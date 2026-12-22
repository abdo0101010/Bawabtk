using CleanArchitecture.Core.Entites.Exams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class ExamAttemptConfig : IEntityTypeConfiguration<ExamAttempt>
    {
        public void Configure(EntityTypeBuilder<ExamAttempt> builder)
        {
            builder.HasKey(a => a.Id);
            builder.HasIndex(a => a._ExamAttemptId).IsUnique();
            builder.HasIndex(a => new { a.ExamId, a.StudentId });

            builder.Property(a => a.Score).HasColumnType("decimal(8,2)");

            builder.HasOne(a => a.Exam)
                   .WithMany(e => e.Attempts)
                   .HasForeignKey(a => a.ExamId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(a => a.Student)
                   .WithMany(sp => sp.ExamAttempts)
                   .HasForeignKey(a => a.StudentId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
