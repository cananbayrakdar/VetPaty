using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Configurations;

public class ClinicWorkingHoursConfiguration : IEntityTypeConfiguration<ClinicWorkingHours>
{
    public void Configure(EntityTypeBuilder<ClinicWorkingHours> builder)
    {
        builder.HasOne(w => w.Clinic)
            .WithMany(c => c.WorkingHours)
            .HasForeignKey(w => w.ClinicId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(w => new { w.ClinicId, w.DayOfWeek }).IsUnique();

        // Kapalı değilse açılış ve kapanış dolu olmalı, açılış kapanıştan önce gelmeli (D39).
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_ClinicWorkingHours_OpenClose",
            "[IsClosed] = 1 OR ([Open] IS NOT NULL AND [Close] IS NOT NULL AND [Open] < [Close])"));

        builder.HasData(
            new ClinicWorkingHours { Id = 1, ClinicId = 1, DayOfWeek = DayOfWeek.Monday, Open = new TimeOnly(9, 0), Close = new TimeOnly(18, 0) },
            new ClinicWorkingHours { Id = 2, ClinicId = 1, DayOfWeek = DayOfWeek.Tuesday, Open = new TimeOnly(9, 0), Close = new TimeOnly(18, 0) },
            new ClinicWorkingHours { Id = 3, ClinicId = 1, DayOfWeek = DayOfWeek.Wednesday, Open = new TimeOnly(9, 0), Close = new TimeOnly(18, 0) },
            new ClinicWorkingHours { Id = 4, ClinicId = 1, DayOfWeek = DayOfWeek.Thursday, Open = new TimeOnly(9, 0), Close = new TimeOnly(18, 0) },
            new ClinicWorkingHours { Id = 5, ClinicId = 1, DayOfWeek = DayOfWeek.Friday, Open = new TimeOnly(9, 0), Close = new TimeOnly(18, 0) },
            new ClinicWorkingHours { Id = 6, ClinicId = 1, DayOfWeek = DayOfWeek.Saturday, Open = new TimeOnly(10, 0), Close = new TimeOnly(14, 0) },
            new ClinicWorkingHours { Id = 7, ClinicId = 1, DayOfWeek = DayOfWeek.Sunday, IsClosed = true });
    }
}
