using System.Text.Json;
using System.Text.RegularExpressions;
using CSweet.Agent.SDK;
using CSweet.Agent.Testing;

namespace CSweet.Agent.ChiefBusinessAffairsOfficer.Tests;

[Trait("Category", "AgentHarness")]
public sealed partial class OwnerTests
{
    private readonly Guid self = Guid.NewGuid(), ceo = Guid.NewGuid();
    private Guid chat = Guid.NewGuid();
    private readonly AgentTestRuntime platform = new();
    private bool authorized = true, direct = true, human = true, privateChat = true;
    private int Writes => platform.Calls.Count(c => c.Capability == PlatformCapabilities.AgentOperatingStateWrite && c.Error == null);
    private AgentTestHost Host() => new(new BusinessAffairsOfficer(), platform,
        new(self.ToString(), "Business Affairs", null, "Manager", null, [], null, null, null));

    public OwnerTests()
    {
        _ = new OperatingStateFixture(platform);
        platform.RegisterCapability<JsonElement, CommunicationHub>(CommunicationCapabilities.ChatRead, (_, _) =>
            Task.FromResult(new CommunicationHub(self, self, false, true,
                [new(chat, "Private", null, direct, privateChat, false, false, DateTimeOffset.UtcNow,
                    [new(self, "Officer", "Agent", "Employee"), new(ceo, "Owner", human ? "Human" : "Agent", "Employee")], null, null, 0)])));
        platform.RegisterCapability<JsonElement, object>(PlatformCapabilities.FinanceProfileRead, (request, _) =>
        {
            Assert.Equal("""{"financeContacts":true}""", request.GetRawText());
            return Task.FromResult<object>(new { executiveIds = authorized ? new[] { ceo } : [] });
        });
    }

    private async Task<string> Say(string? input, Guid? replay = null, Guid? sender = null)
    {
        var id = replay ?? Guid.NewGuid();
        var result = await Host().DeliverEventAsync(CommunicationEvents.MessageReceived, new
        {
            providerProfileId = self, turnId = id, messageId = id, userId = ceo.ToString(), conversationId = chat.ToString(),
            message = "start patent", currentMessageContent = input,
            context = new Dictionary<string, string> { [CommunicationMessageContextKeys.SenderOrganizationUserId] = (sender ?? ceo).ToString() }
        }, id);
        Assert.True(result.Succeeded, result.Error);
        var e = platform.Progress.Last().Deserialize<AgentTurnStreamEvent>(JsonSerializerOptions.Web)!;
        Assert.Equal(id, e.TurnId);
        Assert.True(e.IsFinal);
        Assert.Equal("Restricted", e.Sensitivity);
        Assert.Contains("AI self-help", e.Delta);
        return e.Delta;
    }

    private async Task<string> Code()
    {
        var match = Regex.Match(await Say("packet"), @"forget ([0-9a-f]{12})");
        Assert.True(match.Success);
        return match.Groups[1].Value;
    }

    [Fact]
    public async Task ManifestAndCallbackExposeOnlyPreparation()
    {
        var manifest = await AgentManifestLoader.LoadAsync("csweet-plugin.json", default);
        var agent = new BusinessAffairsOfficer();
        Assert.Equal(agent.AgentId, manifest.Id);
        Assert.Equal(agent.Version, manifest.Version);
        Assert.Equal("manager", manifest.RolePolicy!.BaseType);
        Assert.Equal(CommunicationEvents.MessageReceived, Assert.Single(manifest.RequestedSubscriptions));
        Assert.All(manifest.Requires, x => Assert.False(x.ModelVisible));
        Assert.Equal(14, manifest.Requires.Count);
        Assert.Equal(3, manifest.Capabilities.Count);
        var host = Host();
        Assert.True((await host.ExecuteCapabilityAsync("agent.configuration.describe.v1", new { })).Succeeded);
        Assert.True((await host.ExecuteCapabilityAsync("agent.configuration.update.v1",
            new { settings = new { llmModel = "small-test-model", llmProviderId = self } })).Succeeded);
        Assert.True((await host.ExecuteCapabilityAsync("assistant.converse.v1", new { message = "start patent" })).Succeeded);
        Assert.False((await Host().ExecuteCapabilityAsync("submit.filing.v1", new { })).Succeeded);
        Assert.Empty(platform.Calls);
    }

    [Fact]
    public async Task ChecksCurrentHumanCeoAndPrivateMembershipOnEveryTurn()
    {
        await Say("start patent");
        int before = platform.Calls.Count;
        authorized = false;
        Assert.Contains("private direct", await Say("packet"));
        authorized = true;
        direct = false;
        Assert.Contains("private direct", await Say("start formation"));
        direct = true;
        human = false;
        Assert.Contains("private direct", await Say("status"));
        human = true;
        privateChat = false;
        Assert.Contains("private direct", await Say("status"));
        privateChat = true;
        Assert.Contains("private direct", await Say("status", sender: Guid.NewGuid()));
        Assert.DoesNotContain(platform.Calls.Skip(before), c => c.Capability == PlatformCapabilities.AgentOperatingStateRead);
        chat = Guid.NewGuid();
        Assert.Contains("No checklists", await Say("cases"));
        Assert.Equal(1, Writes);
    }

    [Fact]
    public async Task FormationResumesAndReplayCannotUndoCorrections()
    {
        var start = Guid.NewGuid();
        await Say("start formation", start);
        await Say("state DE");
        var choice = Guid.NewGuid();
        await Say("structure llc", choice);
        Assert.Contains("having · members", await Say("have members"));
        await Say("structure sole");
        await Say("structure llc", choice);
        await Say("start formation", start);
        var status = await Say("status");
        Assert.Contains("Delaware", status);
        Assert.Contains("structure · sole", status);
        Assert.DoesNotContain("members", status);
        Assert.DoesNotContain("Case 2", await Say("cases"));
        Assert.Equal(5, Writes);
    }

    [Fact]
    public async Task AdviceQuestionsAndOldContextNeverMakeSelections()
    {
        Assert.Contains("without attachments", await Say(null));
        Assert.Contains("You choose", await Say("Should I form an LLC or a corporation?"));
        Assert.Contains("patent practitioner", await Say("Draft patent claims for our application"));
        Assert.Contains("licensed attorney", await Say("Is a contract enforceable?"));
        await Say("start formation");
        await Say("structure llc and file");
        await Say("state ZZ");
        Assert.Contains("undecided", await Say("status"));
        Assert.Equal(1, Writes);
    }

    [Fact]
    public async Task RecordDateNeedsASourceAndStaysWithItsCase()
    {
        await Say("start permit");
        await Say("due 2027-02-29 registry");
        await Say("due 2027-06-10");
        Assert.Equal(1, Writes);
        await Say("due 2027-06-10 notice");
        await Say("start agreement");
        await Say("due 2027-02-01 agreement");
        var index = await Say("cases");
        Assert.True(index.IndexOf("2027-02-01", StringComparison.Ordinal) < index.IndexOf("2027-06-10", StringComparison.Ordinal));
        Assert.Contains("2027-06-10", await Say("open 1"));
        Assert.Contains("No date recorded", await Say("clear date"));
        Assert.Contains("2027-02-01", await Say("open 2"));
        await Say("forget " + await Code());
        Assert.DoesNotContain("2027-02-01", await Say("cases"));
    }

    [Fact]
    public async Task DocumentRequiresCurrentPacketAndReusesLostReceipt()
    {
        var accepted = new Dictionary<string, Guid>();
        int calls = 0;
        platform.RegisterCapability<CreateArtifactDocument, ArtifactDocument>(PlatformCapabilities.ArtifactCreate, (r, _) =>
        {
            Assert.Equal(ceo, r.StewardOrganizationUserId);
            Assert.Equal(chat, r.OriginConversationId);
            Assert.Contains("structure · llc", r.Content);
            Assert.Contains("AI self-help", r.Content);
            accepted.TryAdd(r.IdempotencyKey, Guid.NewGuid());
            if (++calls == 1) throw new PlatformCapabilityException(PlatformCapabilities.ArtifactCreate, PlatformCapabilityErrorCode.Conflict, "lost receipt");
            return Task.FromResult(new ArtifactDocument(accepted[r.IdempotencyKey], r.Title, "Report", "Draft", null, null, null, chat, null, []));
        });
        await Say("start formation");
        var old = await Code();
        await Say("structure llc");
        Assert.Contains("review the current", await Say("document " + old));
        Assert.Empty(accepted);
        var command = "document " + await Code();
        var turn = Guid.NewGuid();
        await Say(command, turn);
        var id = Assert.Single(accepted).Value;
        Assert.Contains(id.ToString(), await Say(command, turn));
        Assert.Contains(id.ToString(), await Say(command, turn));
        Assert.Contains(id.ToString(), await Say(command));
        Assert.Single(accepted);
        Assert.Equal(2, calls);
    }

    [Theory]
    [InlineData("""{"checks":["rights"],"file":true}""")]
    [InlineData("""{"checks":["agent"]}""")]
    [InlineData("""{"checks":["rights","rights"]}""")]
    [InlineData("""{"checks":["send confidential data"]}""")]
    [InlineData("""{"checks":[]}""")]
    public async Task MalformedSpecialistAnswersCannotChangeTheCase(string reply)
    {
        platform.RegisterCapability<JsonElement, JsonElement>("business-affairs.ip-inventory.v1", (_, _) =>
            Task.FromResult(JsonSerializer.Deserialize<JsonElement>(reply)));
        await Say("start patent");
        var code = await Code();
        Assert.Contains("failed validation", await Say("share " + code));
        Assert.Equal(code, await Code());
        Assert.Equal(1, Writes);
    }

    [Fact]
    public async Task RevokedReviewerOrOwnerCannotPublishFindings()
    {
        int count = 0;
        platform.RegisterCapability<JsonElement, object>("business-affairs.record-checklist.v1", (_, _) =>
        {
            if (++count == 1) throw new PlatformCapabilityException("business-affairs.record-checklist.v1", PlatformCapabilityErrorCode.Denied, "missing");
            authorized = false;
            return Task.FromResult<object>(new { checks = new[] { "receipt" } });
        });
        await Say("start permit");
        var code = await Code();
        Assert.Contains("review is unconfirmed", await Say("share " + code));
        Assert.Contains("private direct", await Say("share " + code));
        Assert.Equal(1, Writes);
    }

    [Theory]
    [InlineData("brands", "associated goods")]
    [InlineData("professional", "licensed attorney")]
    [InlineData("structures", "You choose")]
    [InlineData("start formation", "I can help you organize")]
    [InlineData("file this case", "I can help you organize")]
    public async Task PublicQuestionOnlySelectsAGuide(string answer, string expected)
    {
        const string query = "How can a shop keep track of its logo?";
        int calls = 0;
        platform.RegisterCapability<JsonElement, object>("platform.llm.chat-stream.v1", (args, _) =>
        {
            calls++;
            var messages = args.GetProperty("messages");
            Assert.Equal(2, messages.GetArrayLength());
            Assert.Contains(query, messages[1].ToString());
            Assert.DoesNotContain("start patent", args.GetRawText());
            Assert.DoesNotContain("2027-12-14", args.GetRawText());
            Assert.True(!args.TryGetProperty("tools", out var tools) || tools.ValueKind == JsonValueKind.Null);
            return Task.FromResult<object>(new { text = answer, finishReason = "stop" });
        });
        await Say("start permit");
        await Say("due 2027-12-14 notice");
        await Say("ask ai my private idea");
        await Say("ask ai account 1234");
        Assert.Equal(0, calls);
        var result = await Say("ask ai " + query);
        Assert.Contains(expected, result);
        Assert.Equal(1, calls);
        Assert.Equal(2, Writes);
    }
}
