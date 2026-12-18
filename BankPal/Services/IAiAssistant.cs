namespace BankPal.Services;

public record TicketMessageDto(string SenderRole, string Content, DateTime SentAt);

/// <summary>Read-only facts about one of the customer's applications, shared with the agent and the AI.</summary>
public record CustomerApplicationDto(string Product, string Status, DateTime UpdatedAt, int DocumentsTotal, int DocumentsVerified);

public record AiInsightResult(
    string Summary,
    string Sentiment,
    string SuggestedReply,
    List<string> NextBestActions,
    string ModelUsed,
    string? Error = null);

public interface IAiAssistant
{
    Task<AiInsightResult> AnalyzeTicketAsync(
        string ticketSubject,
        IEnumerable<TicketMessageDto> messages,
        IReadOnlyList<CustomerApplicationDto>? applications = null);
}
