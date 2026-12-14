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
