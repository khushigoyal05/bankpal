using BankPal.Services;
using System.Text.Json;
using Xunit;

namespace BankPal.Tests;

public class AiResponseParsingTests
{
    private record AiInsightRaw(string? Summary, string? Sentiment, string? SuggestedReply, List<string>? NextBestActions);

    [Fact]
    public void ValidJson_ParsesCorrectly()
    {
        var json = """
            {
                "summary": "Customer cannot log in after password reset.",
                "sentiment": "frustrated",
                "suggestedReply": "We apologize for the inconvenience. Please try clearing your browser cache.",
                "nextBestActions": ["Reset session", "Escalate to L2", "Follow up in 24h"]
            }
            """;
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var result = JsonSerializer.Deserialize<AiInsightRaw>(json, opts);
        Assert.NotNull(result);
        Assert.Equal("frustrated", result.Sentiment);
        Assert.Equal(3, result.NextBestActions?.Count);
    }

    [Fact]
    public void JsonWithMarkdownFence_CanBeExtracted()
    {
        var content = """
            ```json
            {"summary":"test","sentiment":"neutral","suggestedReply":"ok","nextBestActions":[]}
            ```
            """;
        var match = System.Text.RegularExpressions.Regex.Match(content, @"```json\s*([\s\S]*?)```");
        Assert.True(match.Success);
        var json = match.Groups[1].Value.Trim();
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var result = JsonSerializer.Deserialize<AiInsightRaw>(json, opts);
        Assert.NotNull(result);
        Assert.Equal("neutral", result.Sentiment);
    }

    [Fact]
    public void InvalidJson_ReturnsNull()
    {
        var badJson = "This is not JSON at all.";
        try
        {
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            JsonSerializer.Deserialize<AiInsightRaw>(badJson, opts);
            Assert.Fail("Should have thrown");
        }
        catch (JsonException)
        {
            // Expected
        }
    }

    [Fact]
    public void PiiMasking_RemovesEmail()
    {
        var text = "My email is user@example.com and my PAN is ABCDE1234F";
        var masked = System.Text.RegularExpressions.Regex.Replace(text, @"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}", "[REDACTED_EMAIL]");
        masked = System.Text.RegularExpressions.Regex.Replace(masked, @"\b[A-Z]{5}[0-9]{4}[A-Z]\b", "[REDACTED_PAN]");
        Assert.Contains("[REDACTED_EMAIL]", masked);
        Assert.Contains("[REDACTED_PAN]", masked);
        Assert.DoesNotContain("user@example.com", masked);
        Assert.DoesNotContain("ABCDE1234F", masked);
    }
}

public class AiPromptContextTests
{
    private static readonly TicketMessageDto[] Messages =
    [
        new("Customer", "When will my loan be approved? Call me on 9876543210 or mail priya@example.com", new DateTime(2026, 12, 18, 9, 0, 0))
    ];

    [Fact]
    public void ApplicationStatuses_AreIncludedInPrompt()
    {
        var apps = new List<CustomerApplicationDto>
        {
            new("Personal Loan", "Under review", new DateTime(2026, 12, 17), 2, 1),
            new("Savings Account", "Approved", new DateTime(2026, 12, 10), 1, 1)
        };
        var text = LlmAiAssistant.BuildUserContent("Loan status", Messages, apps);

        Assert.Contains("- Personal Loan: Under review (KYC documents: 1 of 2 verified; last updated 2026-12-17)", text);
        Assert.Contains("- Savings Account: Approved", text);
    }

    [Fact]
    public void NoApplications_IsStatedExplicitly()
    {
        Assert.Contains("No applications on record", LlmAiAssistant.BuildUserContent("Hi", Messages, null));
        Assert.Contains("No applications on record", LlmAiAssistant.BuildUserContent("Hi", Messages, []));
    }

    [Fact]
    public void PersonalDetails_AreStillMaskedWithContext()
    {
        var text = LlmAiAssistant.BuildUserContent("Loan status", Messages, [new("Personal Loan", "Submitted", DateTime.UtcNow, 0, 0)]);
        Assert.DoesNotContain("9876543210", text);
        Assert.DoesNotContain("priya@example.com", text);
        Assert.Contains("[REDACTED_PHONE]", text);
        Assert.Contains("[REDACTED_EMAIL]", text);
    }
}
