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

        builder.HasData(
            new ClinicService { Id = 1, Name = "Genel Muayene", DurationMinutes = 30, Price = 450m },
            new ClinicService { Id = 2, Name = "Aşı Uygulaması", DurationMinutes = 15, Price = 300m },
            new ClinicService { Id = 3, Name = "Kan Tahlili", DurationMinutes = 20, Price = 600m },
            new ClinicService { Id = 4, Name = "Ultrason", DurationMinutes = 30, Price = 750m },
            new ClinicService { Id = 5, Name = "Diş Bakımı", DurationMinutes = 45, Price = 900m },
            new ClinicService { Id = 6, Name = "Küçük Cerrahi", DurationMinutes = 60, Price = 1800m });
    }
}
