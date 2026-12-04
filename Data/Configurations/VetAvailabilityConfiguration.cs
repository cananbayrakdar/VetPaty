using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Configurations;

public class VetAvailabilityConfiguration : IEntityTypeConfiguration<VetAvailability>
{
    public void Configure(EntityTypeBuilder<VetAvailability> builder)
    {
        builder.HasOne(a => a.Veterinarian)
            .WithMany(v => v.Availabilities)
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_VetAvailabilities_StartEnd", "[StartTime] < [EndTime]"));
    }
}
