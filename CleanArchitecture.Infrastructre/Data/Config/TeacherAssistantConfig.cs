using CleanArchitecture.Core.Entites.TeacherAssistants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class TeacherAssistantConfig : IEntityTypeConfiguration<TeacherAssistant>
    {
        public void Configure(EntityTypeBuilder<TeacherAssistant> builder)
        {
            builder.HasKey(ta => ta.Id);
            builder.HasIndex(ta => ta._TeacherAssistantId).IsUnique();
            builder.HasIndex(ta => new { ta.TeacherId, ta.AssistantUserId }).IsUnique();

            builder.HasOne(ta => ta.Teacher)
                   .WithMany()
                   .HasForeignKey(ta => ta.TeacherId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(ta => ta.AssistantUser)
                   .WithMany()
                   .HasForeignKey(ta => ta.AssistantUserId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
