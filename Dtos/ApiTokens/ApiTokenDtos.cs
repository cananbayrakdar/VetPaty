using System.ComponentModel.DataAnnotations;

namespace VetPaty.Dtos.ApiTokens;

public class ApiTokenInput
{
    [Required(ErrorMessage = "Token için bir ad yazın.")]
    [StringLength(100, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    [Display(Name = "Token adı")]
    public string Name { get; set; } = string.Empty;
}

// Listede token'ın kendisi veya özeti yer almaz.
public record ApiTokenListItem(int Id, string Name, DateTime CreatedAt, DateTime? LastUsedAt, DateTime? RevokedAt);
