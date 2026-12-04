using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Configurations;

public class PetBreedConfiguration : IEntityTypeConfiguration<PetBreed>
{
    public void Configure(EntityTypeBuilder<PetBreed> builder)
    {
        builder.Property(b => b.Species).HasConversion<string>().HasMaxLength(20);
        builder.Property(b => b.Name).HasMaxLength(100);

        builder.HasIndex(b => new { b.Species, b.Name }).IsUnique();
    }
}
