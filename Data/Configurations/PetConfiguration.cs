using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Configurations;

public class PetConfiguration : IEntityTypeConfiguration<Pet>
{
    public void Configure(EntityTypeBuilder<Pet> builder)
    {
        // Turkish_CI_AS: aramada "ışık" = "IŞIK", "minnoş" = "MİNNOŞ". Veritabanının varsayılanı (Latin1) bunları eşlemez.
        builder.Property(p => p.Name).HasMaxLength(50).UseCollation("Turkish_CI_AS");
        builder.Property(p => p.Species).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Weight).HasPrecision(5, 2);
        builder.Property(p => p.PhotoPath).HasMaxLength(260);

        builder.HasOne(p => p.Owner)
            .WithMany()
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Breed)
            .WithMany()
            .HasForeignKey(p => p.BreedId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t => t.HasCheckConstraint("CK_Pets_Weight", "[Weight] > 0"));
    }
}
