using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Configurations;

public class VaccineRecordConfiguration : IEntityTypeConfiguration<VaccineRecord>
{
    public void Configure(EntityTypeBuilder<VaccineRecord> builder)
    {
        builder.Property(r => r.VaccineName).HasMaxLength(100);
        builder.Property(r => r.Notes).HasMaxLength(500);

        builder.HasOne(r => r.Pet)
            .WithMany(p => p.VaccineRecords)
            .HasForeignKey(r => r.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Veterinarian)
            .WithMany()
            .HasForeignKey(r => r.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        // NextDueDate boşsa koşul NULL olur ve SQL Server kaydı kabul eder.
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_VaccineRecords_NextDueDate", "[NextDueDate] > [AdministeredDate]"));
    }
}
