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
