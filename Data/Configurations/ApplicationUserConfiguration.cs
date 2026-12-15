using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VetPaty.Models.Entities;

namespace VetPaty.Data.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        // Türkçe büyük/küçük harf eşleşmesi: Pet.Name ile aynı gerekçe.
        builder.Property(u => u.FirstName).HasMaxLength(50).UseCollation("Turkish_CI_AS");
        builder.Property(u => u.LastName).HasMaxLength(50).UseCollation("Turkish_CI_AS");
    }
}
