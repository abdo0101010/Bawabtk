using CleanArchitecture.Core.Entites;
using CleanArchitecture.Core.Entites.StudentAnswers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class StudentAnswerConfig : IEntityTypeConfiguration<StudentAnswer>
    {
        public void Configure(EntityTypeBuilder<StudentAnswer> builder)
        {
            builder.HasKey(sa => sa.Id);
            builder.HasIndex(sa => sa._StudentAnswerId).IsUnique();

            builder.Property(sa => sa.PointsAwarded).HasColumnType("decimal(18,2)");

            builder.HasOne(sa => sa.ExamResult)
                   .WithMany()
                   .HasForeignKey(sa => sa.ExamResultId)
                   .OnDelete(DeleteBehavior.Cascade);

            // NoAction, not Cascade: Questions already cascade from Exams and so do ExamResults,
            // so a cascade from Questions to StudentAnswers would be a second delete path to the
            // same table and SQL Server refuses to create the table (error 1785).
            builder.HasOne(sa => sa.Question)
                   .WithMany()
                   .HasForeignKey(sa => sa.QuestionId)
                   .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(sa => sa.SelectedOption)
                   .WithMany()
                   .HasForeignKey(sa => sa.SelectedOptionId)
                   .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
