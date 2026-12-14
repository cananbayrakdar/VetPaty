namespace VetPaty.Common;

// Geçmişi olabilen kayıtların (hizmet, veteriner, hayvan) silme sonucu (D12).
// Geçmişi yoksa kayıt gerçekten silinir; varsa IsActive = false yapılıp arşivlenir.
public enum DeleteOutcome
{
    Deleted,
    Archived
}
