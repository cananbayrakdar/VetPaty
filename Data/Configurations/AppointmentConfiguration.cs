using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Configurations;

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Price).HasPrecision(10, 2);
        builder.Property(a => a.OwnerNote).HasMaxLength(500);
        builder.Property(a => a.RejectionReason).HasMaxLength(500);

        builder.HasOne(a => a.Pet)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Veterinarian)
            .WithMany(v => v.Appointments)
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.ClinicService)
            .WithMany()
            .HasForeignKey(a => a.ClinicServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.VeterinarianId, a.StartTime });

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Appointments_EndTime",
                "[EndTime] = DATEADD(minute, [DurationMinutes], [StartTime])");
            t.HasCheckConstraint("CK_Appointments_DurationMinutes", "[DurationMinutes] > 0");
            t.HasCheckConstraint("CK_Appointments_Price", "[Price] >= 0");
        });
    }
}
