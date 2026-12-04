using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Configurations;

public class VetTimeOffConfiguration : IEntityTypeConfiguration<VetTimeOff>
{
    public void Configure(EntityTypeBuilder<VetTimeOff> builder)
    {
        builder.Property(t => t.Reason).HasMaxLength(200);

        builder.HasOne(t => t.Veterinarian)
            .WithMany(v => v.TimeOffs)
            .HasForeignKey(t => t.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_VetTimeOffs_StartEnd", "[StartDateTime] < [EndDateTime]"));
    }
}
