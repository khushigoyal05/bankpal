using System.ComponentModel.DataAnnotations;

namespace BankPal.Models;

public enum TicketStatus { Open, InProgress, Resolved, Closed }
public enum TicketPriority { Low, Medium, High }

public class SupportTicket
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = string.Empty;
    public string? AssignedAgentId { get; set; }
    [Required, MaxLength(200)] public string Subject { get; set; } = string.Empty;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<TicketMessage> Messages { get; set; } = new List<TicketMessage>();
    public AiInsight? AiInsight { get; set; }
}

public class TicketMessage
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    [Required] public string SenderId { get; set; } = string.Empty;
    [Required, MaxLength(5000)] public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public SupportTicket Ticket { get; set; } = null!;
}

public class AiInsight
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string Sentiment { get; set; } = string.Empty;
    public string SuggestedReply { get; set; } = string.Empty;
    public string NextBestActionsJson { get; set; } = "[]";
    public string ModelUsed { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public SupportTicket Ticket { get; set; } = null!;
}
