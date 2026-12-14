using System.ComponentModel.DataAnnotations;

namespace BankPal.Models;

public class Product
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string Category { get; set; } = string.Empty;
    [MaxLength(1000)] public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
