using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;
using VetPaty.Models.Enums;

namespace VetPaty.Data.Configurations;

public class PetBreedConfiguration : IEntityTypeConfiguration<PetBreed>
{
    public void Configure(EntityTypeBuilder<PetBreed> builder)
    {
        builder.Property(b => b.Species).HasConversion<string>().HasMaxLength(20);
        builder.Property(b => b.Name).HasMaxLength(100);

        builder.HasIndex(b => new { b.Species, b.Name }).IsUnique();

        builder.HasData(
            new PetBreed { Id = 1, Species = Species.Kedi, Name = "Tekir" },
            new PetBreed { Id = 2, Species = Species.Kedi, Name = "Van Kedisi" },
            new PetBreed { Id = 3, Species = Species.Kedi, Name = "Ankara Kedisi" },
            new PetBreed { Id = 4, Species = Species.Kedi, Name = "British Shorthair" },
            new PetBreed { Id = 5, Species = Species.Kedi, Name = "Scottish Fold" },
            new PetBreed { Id = 6, Species = Species.Kedi, Name = "Siyam" },
            new PetBreed { Id = 7, Species = Species.Köpek, Name = "Kangal" },
            new PetBreed { Id = 8, Species = Species.Köpek, Name = "Golden Retriever" },
            new PetBreed { Id = 9, Species = Species.Köpek, Name = "Labrador Retriever" },
            new PetBreed { Id = 10, Species = Species.Köpek, Name = "Alman Çoban Köpeği" },
            new PetBreed { Id = 11, Species = Species.Köpek, Name = "Poodle" },
            new PetBreed { Id = 12, Species = Species.Köpek, Name = "Yorkshire Terrier" },
            new PetBreed { Id = 13, Species = Species.Kuş, Name = "Muhabbet Kuşu" },
            new PetBreed { Id = 14, Species = Species.Kuş, Name = "Sultan Papağanı" },
            new PetBreed { Id = 15, Species = Species.Kuş, Name = "Kanarya" },
            new PetBreed { Id = 16, Species = Species.Tavşan, Name = "Hollanda Lop" },
            new PetBreed { Id = 17, Species = Species.Tavşan, Name = "Aslan Başlı" });
    }
}
