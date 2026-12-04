using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Configurations;

public class ClinicServiceConfiguration : IEntityTypeConfiguration<ClinicService>
{
    public void Configure(EntityTypeBuilder<ClinicService> builder)
    {
        builder.Property(s => s.Name).HasMaxLength(100);
        builder.Property(s => s.Description).HasMaxLength(500);
        builder.Property(s => s.Price).HasPrecision(10, 2);

        builder.HasIndex(s => s.Name).IsUnique();

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_ClinicServices_DurationMinutes", "[DurationMinutes] > 0");
            t.HasCheckConstraint("CK_ClinicServices_Price", "[Price] >= 0");
        });
    }
}
