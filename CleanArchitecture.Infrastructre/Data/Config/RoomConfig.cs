using CleanArchitecture.Core.Entites.Centers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class RoomConfig : IEntityTypeConfiguration<Room>
    {
        public void Configure(EntityTypeBuilder<Room> builder)
        {
            builder.HasKey(r => r.Id);
            builder.HasIndex(r => r._RoomId).IsUnique();
            builder.HasIndex(r => new { r.CenterId, r.Name }).IsUnique();

            builder.Property(r => r.Name).IsRequired().HasMaxLength(50);

            builder.HasOne(r => r.Center)
                   .WithMany(c => c.Rooms)
                   .HasForeignKey(r => r.CenterId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
