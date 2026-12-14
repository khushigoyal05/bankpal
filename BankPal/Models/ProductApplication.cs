using System.ComponentModel.DataAnnotations;

namespace BankPal.Models;

public class ProductApplication
{
    public int Id { get; set; }
    public int CustomerProfileId { get; set; }
    public int ProductId { get; set; }
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Submitted;
    [MaxLength(2000)] public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public CustomerProfile CustomerProfile { get; set; } = null!;
    public Product Product { get; set; } = null!;
    public ICollection<KycDocument> KycDocuments { get; set; } = new List<KycDocument>();
}
