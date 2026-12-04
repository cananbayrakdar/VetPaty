using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Configurations;

public class SpecialtyConfiguration : IEntityTypeConfiguration<Specialty>
{
    public void Configure(EntityTypeBuilder<Specialty> builder)
    {
        builder.Property(s => s.Name).HasMaxLength(100);
        builder.HasIndex(s => s.Name).IsUnique();

        builder.HasData(
            new Specialty { Id = 1, Name = "İç Hastalıkları" },
            new Specialty { Id = 2, Name = "Cerrahi" },
            new Specialty { Id = 3, Name = "Ortopedi" },
            new Specialty { Id = 4, Name = "Dermatoloji" },
            new Specialty { Id = 5, Name = "Diş Sağlığı" },
            new Specialty { Id = 6, Name = "Egzotik Hayvanlar" });
    }
}
