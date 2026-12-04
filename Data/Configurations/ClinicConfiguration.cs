using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Configurations;

public class ClinicConfiguration : IEntityTypeConfiguration<Clinic>
{
    public void Configure(EntityTypeBuilder<Clinic> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(100);
        builder.Property(c => c.Address).HasMaxLength(250);
        builder.Property(c => c.Phone).HasMaxLength(20);
        builder.Property(c => c.Email).HasMaxLength(100);
        builder.Property(c => c.Description).HasMaxLength(1000);

        // Örnek veridir, gerçek bir kliniğe ait değildir.
        builder.HasData(new Clinic
        {
            Id = 1,
            Name = "VetPaty Veteriner Kliniği",
            Address = "Serdivan, Sakarya",
            Phone = "0 (264) 000 00 00",
            Email = "iletisim@vetpaty.example"
        });
    }
}
