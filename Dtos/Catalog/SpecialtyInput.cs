using System.ComponentModel.DataAnnotations;

namespace VetPaty.Dtos.Catalog;

public class SpecialtyInput
{
    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Uzmanlık adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Uzmanlık adı")]
    public string Name { get; set; } = string.Empty;
}

// Liste sayfası için: kaç veterinere bağlı olduğu da gösterilir (silme kuralını anlamak kolaylaşır).
public record SpecialtyListItem(int Id, string Name, int VeterinarianCount);
