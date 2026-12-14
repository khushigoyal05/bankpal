using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using BankPal.Models;

namespace BankPal.Data;

public class ApplicationUser : IdentityUser
{
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public CustomerProfile? CustomerProfile { get; set; }
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<SupportTicket> SupportTickets { get; set; } = new List<SupportTicket>();
}

