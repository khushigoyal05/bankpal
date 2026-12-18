using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BankPal.Services;

public partial class LlmAiAssistant(IConfiguration config, ILogger<LlmAiAssistant> logger) : IAiAssistant
{
    private const string SystemPrompt = """
        You are an AI assistant helping a bank support agent at BankPal.
        Analyze the following customer support ticket and respond with ONLY valid JSON in this exact format:
        {
          "summary": "2-3 sentence summary of the customer's issue",
          "sentiment": "one of: positive, negative, neutral, frustrated",
          "suggestedReply": "a professional reply the agent can send to the customer",
          "nextBestActions": ["action 1", "action 2", "action 3"]
        }
        Rules:
        - Be professional and empathetic.
        - Do not invent bank policies or product details.
        - Do not include any personal information in your response.
        - Focus on resolving the customer's issue efficiently.
        - You may be given the customer's application records from the bank's system. Use them when they
          are relevant (for example, to tell the customer the current status of an application), state only
          what the records show, and never promise an approval, a decision or a timeline.
        Respond with ONLY the JSON object, no markdown formatting.
        """;

    public async Task<AiInsightResult> AnalyzeTicketAsync(
        string ticketSubject,
        IEnumerable<TicketMessageDto> messages,
        IReadOnlyList<CustomerApplicationDto>? applications = null)
    {
        // Any OpenAI-compatible chat/completions endpoint works here.
        // Configure Ai:BaseUrl, Ai:ApiKey, Ai:Model to point at the provider.
        var baseUrl = config["Ai:BaseUrl"] ?? "https://openrouter.ai/api/v1/chat/completions";
        var model = config["Ai:Model"] ?? "google/gemma-4-26b-a4b-it:free";
        var apiKey = config["Ai:ApiKey"] ?? string.Empty;

        var userContent = BuildUserContent(ticketSubject, messages, applications);
        return await CallWithRetry(baseUrl, apiKey, model, userContent, 0);
    }

    /// <summary>
    /// Builds the user message sent to the model: masked ticket text plus, when available, the customer's
    /// application statuses (product names and statuses only, no documents or personal details).
    /// </summary>
    public static string BuildUserContent(
        string ticketSubject,
        IEnumerable<TicketMessageDto> messages,
        IReadOnlyList<CustomerApplicationDto>? applications)
    {
        var history = string.Join("\n\n", messages.Select(m =>
            $"[{m.SenderRole}] ({m.SentAt:yyyy-MM-dd HH:mm}): {MaskPii(m.Content)}"));

        var records = applications is { Count: > 0 }
            ? string.Join("\n", applications.Select(a =>
                $"- {a.Product}: {a.Status} (KYC documents: {a.DocumentsVerified} of {a.DocumentsTotal} verified; last updated {a.UpdatedAt:yyyy-MM-dd})"))
            : "- No applications on record.";

        return $"Ticket subject: {MaskPii(ticketSubject)}\n\n" +
               $"Customer's applications (from bank records):\n{records}\n\n" +
               $"Conversation:\n{history}";
    }

    private async Task<AiInsightResult> CallWithRetry(string baseUrl, string apiKey, string model, string userContent, int attempt)
    {
        try
        {
            using var http = new HttpClient();
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var body = JsonSerializer.Serialize(new
            {
                model,
                messages = new[]
                {
                    new { role = "system", content = SystemPrompt },
                    new { role = "user", content = userContent }
                },
                temperature = 0.3,
                max_tokens = 1024
            });

            var response = await http.PostAsync(
                baseUrl,
                new StringContent(body, Encoding.UTF8, "application/json"));

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                logger.LogWarning("AI endpoint returned {Status}: {Body}", response.StatusCode, errorBody);
                var status = (int)response.StatusCode;
                if ((status == 429 || status >= 500) && attempt < 2)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2 * (attempt + 1)));
                    return await CallWithRetry(baseUrl, apiKey, model, userContent, attempt + 1);
                }
                var detail = string.IsNullOrEmpty(apiKey) ? "No AI API key is configured."
                    : status is 429 or 503 ? "The AI service is busy or rate-limited. Please try again in a few seconds."
                    : $"The AI service returned an error ({status}). Please try again.";
                return Fallback(model, detail);
            }

            var json = await response.Content.ReadAsStringAsync();
            var doc = JsonDocument.Parse(json);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? string.Empty;

            return ParseInsight(content, model) ?? (attempt == 0
                ? await CallWithRetry(baseUrl, apiKey, model, userContent, 1)
                : Fallback(model));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "AI call failed on attempt {Attempt}", attempt);
            if (attempt == 0) return await CallWithRetry(baseUrl, apiKey, model, userContent, 1);
            return Fallback(model, "Could not reach the AI service. Please try again.");
        }
    }

    private static AiInsightResult? ParseInsight(string content, string model)
    {
        // Try direct parse
        var result = TryDeserialize(content, model);
        if (result != null) return result;

        // Try extracting from markdown code fence
        var match = JsonFenceRegex().Match(content);
        if (match.Success) return TryDeserialize(match.Groups[1].Value, model);

        return null;
    }

    private static AiInsightResult? TryDeserialize(string json, string model)
    {
        try
        {
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var raw = JsonSerializer.Deserialize<AiInsightRaw>(json.Trim(), opts);
            if (raw == null) return null;
            return new AiInsightResult(
                raw.Summary ?? string.Empty,
                raw.Sentiment ?? "unknown",
                raw.SuggestedReply ?? string.Empty,
                raw.NextBestActions ?? [],
                model);
        }
        catch { return null; }
    }

    private static AiInsightResult Fallback(string model, string? detail = null) =>
        new(string.Empty, "unknown", string.Empty, [], model,
            detail ?? "The AI service returned a response that could not be read. Please try again.");

    private static string MaskPii(string text)
    {
        text = EmailRegex().Replace(text, "[REDACTED_EMAIL]");
        text = PhoneRegex().Replace(text, "[REDACTED_PHONE]");
        text = PanRegex().Replace(text, "[REDACTED_PAN]");
        text = AadhaarRegex().Replace(text, "[REDACTED_AADHAAR]");
        text = AccountRegex().Replace(text, "[REDACTED_ACCOUNT]");
        return text;
    }

    [GeneratedRegex(@"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}")]
    private static partial Regex EmailRegex();
    [GeneratedRegex(@"\b[6-9]\d{9}\b")]
    private static partial Regex PhoneRegex();
    [GeneratedRegex(@"\b[A-Z]{5}[0-9]{4}[A-Z]\b")]
    private static partial Regex PanRegex();
    [GeneratedRegex(@"\b\d{4}\s?\d{4}\s?\d{4}\b")]
    private static partial Regex AadhaarRegex();
    [GeneratedRegex(@"(?i)account\s*[:#]?\s*\d{6,}")]
    private static partial Regex AccountRegex();
    [GeneratedRegex(@"```json\s*([\s\S]*?)```")]
    private static partial Regex JsonFenceRegex();

    private record AiInsightRaw(string? Summary, string? Sentiment, string? SuggestedReply, List<string>? NextBestActions);
}
