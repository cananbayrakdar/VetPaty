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
    }
}
