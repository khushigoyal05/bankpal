using System.ComponentModel.DataAnnotations;

namespace BankPal.Models;

public enum DocumentType
{
    PanCard,
    AadhaarCard,
    Passport,
    AddressProof,
    IncomeProof
}

public enum VerificationStatus
{
    Pending,
    Verified,
    Rejected
}

public class KycDocument
{
    public int Id { get; set; }
    public int CustomerProfileId { get; set; }
    public int ApplicationId { get; set; }
    public DocumentType DocumentType { get; set; }
    [Required, MaxLength(255)] public string FileName { get; set; } = string.Empty;
    [Required, MaxLength(500)] public string StorageKey { get; set; } = string.Empty;
    [MaxLength(100)] public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public CustomerProfile CustomerProfile { get; set; } = null!;
    public ProductApplication Application { get; set; } = null!;
}
