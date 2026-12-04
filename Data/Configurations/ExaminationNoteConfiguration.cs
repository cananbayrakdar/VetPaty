using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Configurations;

public class ExaminationNoteConfiguration : IEntityTypeConfiguration<ExaminationNote>
{
    public void Configure(EntityTypeBuilder<ExaminationNote> builder)
    {
        builder.Property(n => n.Notes).HasMaxLength(2000);
        builder.Property(n => n.Treatment).HasMaxLength(2000);

        // Bire-bir ilişki: EF Core AppointmentId için unique index oluşturur.
        builder.HasOne(n => n.Appointment)
            .WithOne(a => a.ExaminationNote)
            .HasForeignKey<ExaminationNote>(n => n.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
