using CleanArchitecture.Core.Entites.ExamResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class ExamResultConfig : IEntityTypeConfiguration<ExamResult>
    {
        public void Configure(EntityTypeBuilder<ExamResult> builder)
        {
            builder.HasKey(er => er.Id);
            builder.HasIndex(er => er._ExamResultId).IsUnique();
            // Not unique: a student can sit the same exam more than once (Exam.AttemptsAllowed).
            builder.HasIndex(er => new { er.ExamId, er.StudentId });
            builder.Property(er => er.Score).HasColumnType("decimal(8,2)");
            builder.Property(er => er.TeacherFeedback).HasMaxLength(500);
            builder.HasOne(er => er.Student)
                   .WithMany(sp => sp.ExamResults)
                   .HasForeignKey(er => er.StudentId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    
    }
}
