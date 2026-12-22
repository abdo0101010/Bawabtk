using CleanArchitecture.Core.Entites.Centers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArchitecture.Infrastructre.Data.Config
{
    public class CenterConfig : IEntityTypeConfiguration<Center>
    {
        public void Configure(EntityTypeBuilder<Center> builder)
        {
            builder.HasKey(c => c.Id);
            builder.HasIndex(c => c._CenterId).IsUnique();

            builder.Property(c => c.Name).IsRequired().HasMaxLength(150);
            builder.Property(c => c.Address).HasMaxLength(250);
            builder.Property(c => c.PhoneNumber).HasMaxLength(20);
        }
    }
}
