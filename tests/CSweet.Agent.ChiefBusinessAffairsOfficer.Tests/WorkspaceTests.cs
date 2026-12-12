using System.Text.Json;

namespace CSweet.Agent.ChiefBusinessAffairsOfficer.Tests;

public sealed partial class OwnerTests
{
    [Fact]
    public async Task WorkspaceSelectionSurvivesReplayAndInvalidatesPreviousApproval()
    {
        var reference = Guid.NewGuid();
        var turn = Guid.NewGuid();
        var request = $"Prepare formation for {reference:N} state CA structure llc";
        Assert.Contains("share ", await Say(request, turn));
        var old = await Code();
        await Say(request, turn);
        await Say(request);
        Assert.Equal(old, await Code());
        Assert.DoesNotContain("Case 2", await Say("cases"));
        await Say(request.Replace("CA", "DE"));
        Assert.Contains("review the current", await Say("share " + old));
        Assert.DoesNotContain(platform.Calls, c => c.Capability.StartsWith("business-affairs."));
        Assert.DoesNotContain(reference.ToString("N"), await Say("packet"));
        var current = await Code();
        await Say($"Prepare patent for {reference:N} applicant company");
        Assert.Equal(current, await Code());
    }

    [Fact]
    public async Task ReopenReportedWorkspaceAfterSwitchAndReplayPreservesOneReview()
    {
        platform.RegisterCapability<JsonElement, object>("business-affairs.formation-checklist.v1", (_, _) =>
            Task.FromResult<object>(new { checks = new[] { "agent" } }));
        platform.RegisterCapability<JsonElement, object>("business-affairs.official-source.v1", (_, _) =>
            Task.FromResult<object>(new { source = "ca", heading = "Business Entities", match = "Name Reservations",
                sha256 = new string('c', 64), checkedAt = DateTimeOffset.UtcNow }));
        platform.RegisterCapability<JsonElement, object>("business-affairs.filing-guide.v1", (request, _) =>
            Task.FromResult<object>(new { packetHash = request.GetProperty("packetHash").GetString(),
                sourceHash = request.GetProperty("sourceHash").GetString(), steps = new[] { "registry", "verify", "receipt" } }));
        var request = $"Prepare formation for {Guid.NewGuid():N} state CA structure llc";
        await Say(request);
        foreach (var step in new[] { "share", "research", "guide", "sent" }) await Say(step + " " + await Code());
        var receipt = await Code();
        await Say("start permit");
        var turn = Guid.NewGuid();
        var resumed = await Say(request, turn);
        Assert.Contains("Owner-reported progress · sent", resumed);
        Assert.Contains("accepted " + receipt, resumed);
        var writes = Writes;
        Assert.Contains("Already recorded", await Say(request, turn));
        Assert.Contains("No changes were saved", await Say(request.Replace("CA", "DE")));
        Assert.Contains("No changes were saved", await Say(request.Replace("llc", "corporation")));
        Assert.Equal(writes, Writes);
        Assert.Equal(receipt, await Code());
        await Say("accepted " + receipt);
        Assert.Contains("Owner-reported progress · accepted", await Say(request));
        Assert.Equal(3, platform.Calls.Count(c => c.Capability.StartsWith("business-affairs.")));
        Assert.DoesNotContain("Case 3", await Say("cases"));
    }

    [Fact]
    public async Task ExtraPrivateFieldsCannotReachTheReviewer()
    {
        var id = Guid.NewGuid();
        await Say($"Prepare formation for {id:N} state CA name secret");
        await Say($"Prepare formation for {id:N} state CA state CA");
        await Say($"Prepare patent for {id:N} applicant company structure llc");
        Assert.Equal(0, Writes);
        Assert.DoesNotContain(platform.Calls, x => x.Arguments.GetRawText().Contains("secret"));
    }

    [Theory]
    [InlineData("How do I get an EIN?", "free IRS service")]
    [InlineData("ein recover", "Letter 147C")]
    [InlineData("ein alternatives", "Form SS-4")]
    public async Task EinHelpUsesNoPrivateRecordOrModel(string question, string answer)
    {
        Assert.Contains(answer, await Say(question));
        Assert.Equal(0, Writes);
        Assert.DoesNotContain(platform.Calls, x => x.Capability.Contains("llm") || x.Capability.Contains("operating-state"));
    }
}
