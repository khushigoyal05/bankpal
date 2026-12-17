namespace BankPal.Services;

public record TicketMessageDto(string SenderRole, string Content, DateTime SentAt);

public record AiInsightResult(
    string Summary,
    string Sentiment,
    string SuggestedReply,
    List<string> NextBestActions,
    string ModelUsed,
    string? Error = null);

public interface IAiAssistant
{
    Task<AiInsightResult> AnalyzeTicketAsync(string ticketSubject, IEnumerable<TicketMessageDto> messages);
}
