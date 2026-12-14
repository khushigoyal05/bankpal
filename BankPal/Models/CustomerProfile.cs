using System.ComponentModel.DataAnnotations;

namespace BankPal.Models;

public class CustomerProfile
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    [MaxLength(500)] public string Address { get; set; } = string.Empty;
    [MaxLength(15)] public string Phone { get; set; } = string.Empty;
    [MaxLength(10)] public string PanNumber { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<ProductApplication> ProductApplications { get; set; } = new List<ProductApplication>();
    public ICollection<KycDocument> KycDocuments { get; set; } = new List<KycDocument>();
}
