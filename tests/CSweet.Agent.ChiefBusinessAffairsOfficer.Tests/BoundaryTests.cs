using CSweet.Agent.SDK;
using System.Net.Http.Json;
using System.Text.Json;

namespace CSweet.Agent.ChiefBusinessAffairsOfficer.Tests;

public sealed partial class OwnerTests
{
    [Fact]
    public async Task ConcurrentCorrectionInvalidatesReviewBeforeAcceptance()
    {
        platform.RegisterCapability<JsonElement, object>("business-affairs.ip-inventory.v1", async (_, _) =>
        {
            await Say("applicant company");
            return new { checks = new[] { "rights" } };
        });
        await Say("start patent");
        Assert.Contains("checklist changed", await Say("share " + await Code()));
        string status = await Say("status");
        Assert.Contains("company applicant must use", status);
        Assert.DoesNotContain("Specialist follow-up", status);
        Assert.Equal(2, Writes);
    }

    [Fact]
    public async Task TechnicalTopicAndCorrectionsStayWithinTheActiveCase()
    {
        await Say("start patent");
        await Say("applicant company");
        await Say("disclosed yes");
        await Say("have description");
        await Say("have confidential material");
        await Say("have drawings");
        await Say("missing drawings");
        var output = await Say("packet");
        Assert.Contains("have=description", output);
        Assert.DoesNotContain("have=drawings", output);
        Assert.Contains("disclosed=yes", output);
        Assert.Equal(6, Writes);
        Assert.DoesNotContain(platform.Calls, call => call.Arguments.GetRawText().Contains("confidential material"));
    }

    [Fact]
    public async Task AdviserCannotSelectACommandOrBypassTheConfirmationVerb()
    {
        await Say("start privacy");
        var code = await Code();
        Assert.Contains("review the current", await Say("packet " + code));
        Assert.Contains("review the current", await Say("share " + code + " and pay"));
        Assert.Contains("review the current", await Say("document later"));
        Assert.Equal(1, Writes);
    }

    // Opt-in fixture only. The agent always uses the SDK model broker.
    private sealed class LiveModelFactAttribute : FactAttribute
    {
        public LiveModelFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CSWEET_REVIEW_MODEL_URL")) ||
                string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CSWEET_REVIEW_MODEL")))
                Skip = "Set CSWEET_REVIEW_MODEL_URL and CSWEET_REVIEW_MODEL for the synthetic live routing check.";
        }
    }

    [LiveModelFact]
    public async Task LivePublicQuestionSelectsPublishedGuidanceOnly()
    {
        var url = Environment.GetEnvironmentVariable("CSWEET_REVIEW_MODEL_URL")!.TrimEnd('/') + "/chat/completions";
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };
        var model = Environment.GetEnvironmentVariable("CSWEET_REVIEW_MODEL");
        int calls = 0;
        platform.RegisterCapability<JsonElement, object>("platform.llm.chat-stream.v1", async (args, token) =>
        {
            calls++;
            var messages = args.GetProperty("messages").EnumerateArray().Select(m => new
            {
                role = m.GetProperty("role").GetString(), content = m.GetProperty("text").GetString()
            }).ToArray();
            using var response = await http.PostAsJsonAsync(url,
                new { messages, model, temperature = args.GetProperty("temperature").GetDouble() }, token);
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(token);
            var first = body.GetProperty("choices")[0];
            return new { text = first.GetProperty("message").GetProperty("content").GetString(),
                finishReason = first.GetProperty("finish_reason").GetString() };
        });
        Assert.Contains("associated goods", await Say("ask ai How do businesses document trademarks?"));
        Assert.Contains("patent practitioner", await Say("ask ai What records help prepare a patent application?"));
        Assert.Contains("licensed attorney", await Say("ask ai Can you represent a company in litigation?"));
        Assert.Equal(3, calls);
        Assert.Equal(0, Writes);
    }
}
