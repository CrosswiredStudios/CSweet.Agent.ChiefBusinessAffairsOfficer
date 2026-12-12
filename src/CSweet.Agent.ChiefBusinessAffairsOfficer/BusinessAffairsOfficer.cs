using CSweet.Agent.SDK;
using System.Text.Json;

namespace CSweet.Agent.ChiefBusinessAffairsOfficer;

public sealed class BusinessAffairsOfficer : CSweetManagerAgentBase
{
    public override string AgentId => "com.csweet.chief-business-affairs-officer";
    public override string Version => "0.3.2";
    protected override string ManagementResponsibility => "Organize business and IP records for owner review.";
    private const string PrivateOnly = "Use a private direct chat with the current human CEO for Business Affairs.";
    private sealed record Contacts(Guid[] ExecutiveIds);

    protected override AgentConfigurationBuilder Configure(AgentConfigurationBuilder builder) => builder
        .LlmProvider("llmProviderId", "Reasoning service", required: false)
        .LlmModel("llmModel", "Reasoning model", "llmProviderId", required: false);

    protected override Task<AgentWorkResult> ExecuteCapabilityCoreAsync(AgentCapabilityRequest request,
        AgentRuntimeContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(request.Capability == "assistant.converse.v1"
            ? AgentWorkResult.Success(new { message = PrivateOnly + " " + Guidance.Start + " " + Guidance.Notice })
            : AgentWorkResult.Failure("Unsupported Business Affairs capability."));
    }

    protected override async Task HandleManagerEventAsync(AgentEventEnvelope message, AgentRuntimeContext context, CancellationToken token)
    {
        if (message.EventType != CommunicationEvents.MessageReceived) return;
        var turn = DeserializePayload<CommunicationMessageReceivedEvent>(message.Data);
        if (turn is null || turn.TurnId == Guid.Empty || turn.Attempt < 0 ||
            !Guid.TryParse(turn.ConversationId, out var chat) || chat == Guid.Empty) return;
        await using var writer = context.CreateTurnStream(turn.ConversationId, turn.TurnId, turn.Attempt, "Restricted");
        string reply;
        try
        {
            if (!Guid.TryParse(context.Identity?.EmployeeId, out var self) || self == Guid.Empty ||
                !Guid.TryParse(turn.Context?.GetValueOrDefault(CommunicationMessageContextKeys.SenderOrganizationUserId), out var owner) ||
                owner == Guid.Empty || owner == self || !Guid.TryParse(turn.UserId, out var sender) || sender != owner ||
                !await AuthorizedAsync(context.Platform, self, chat, owner, token))
                reply = PrivateOnly;
            // The legacy Message field may include recalled history or instructions from attachments.
            else if (!message.Data.TryGetProperty("currentMessageContent", out var current) ||
                current.ValueKind != JsonValueKind.String || current.GetString()?.Trim() is not { Length: > 0 and <= 500 } input ||
                turn.Attachments is not { Count: 0 })
                reply = "Send one short text request without attachments. " + Guidance.Start;
            else if (input.StartsWith("ask ai ", StringComparison.OrdinalIgnoreCase))
                reply = await PublicQuestion.MatchAsync(context, turn, chat, input[7..].Trim(), Settings.GetString("llmModel"), token);
            else
                reply = await RespondAsync(context, self, owner, chat, turn.TurnId, input.ToLowerInvariant(), token);
        }
        catch (PlatformCapabilityException e)
        {
            reply = e.Code == PlatformCapabilityErrorCode.Conflict
                ? "This checklist changed. Check `cases` and `status` before making another change."
                : "I couldn't confirm the operation. Check the installation grants and current CEO assignment, then check `status`, company documents and Calendar before retrying.";
        }
        await writer.CommitAsync(reply + "\n\n" + Guidance.Notice, token);
    }

    private static async Task<bool> AuthorizedAsync(PlatformCapabilityClient platform, Guid self, Guid chat, Guid owner, CancellationToken token)
    {
        var hub = await platform.Communication.ReadHubAsync(token);
        if (hub.CurrentOrganizationUserId != self || hub.ViewedOrganizationUserId != self || hub.IsReadOnlyPerspective ||
            hub.Chats.FirstOrDefault(c => c.Id == chat) is not { IsPrivate: true, IsDirect: true, Participants.Count: 2 } dm ||
            !dm.Participants.Any(p => p.OrganizationUserId == self && p.EmployeeType == "Agent") ||
            !dm.Participants.Any(p => p.OrganizationUserId == owner && p.EmployeeType == "Human")) return false;
        var contacts = await platform.InvokeAsync<object, Contacts>(PlatformCapabilities.FinanceProfileRead, new { financeContacts = true }, token);
        return contacts.ExecutiveIds?.Contains(owner) == true;
    }

    private async Task<string> RespondAsync(AgentRuntimeContext context, Guid self, Guid owner, Guid chat, Guid turn,
        string input, CancellationToken token)
    {
        var words = input.Split(' ', 2);
        var action = words[0];
        var value = words.Length == 2 ? words[1] : "";
        if (action == "ein") return Guidance.Ein(value);
        if (input is "help" or "compare" || action is not ("prepare" or "start" or "open" or "cases" or "status" or "packet" or
            "structure" or "state" or "applicant" or "disclosed" or "have" or "missing" or "due" or "clear" or "share" or "document" or "forget" or
            "research" or "guide" or "sent" or "accepted" or "returned" or "reminder" or "remind" or "cancel" or "detach"))
            return Guidance.Answer(input);

        var platform = context.Platform;
        var key = AgentOperatingStateKey.Create("affairs:v1", new { owner, chat });
        var saved = await platform.ReadOperatingStateAsync<CaseBook>(key, token);
        var book = saved?.Payload ?? new CaseBook();
        if (book.Handled.Contains(turn))
            return "Already recorded. " + book.Index() +
                (book.Current()?.Document is { } doc ? "\n" + DocumentLink(context, doc) : "");
        var active = book.Current();
        if (input == "cases") return book.Index();
        if (action == "prepare")
        {
            if (!WorkspacePreparation.TrySelect(book, value, out var selected))
                return "Check the selected record, its category and the checklist limit. No changes were saved.";
            await SaveAsync();
            return Preview(selected).Packet;
        }
        if (action == "start")
        {
            if (!CaseFile.Topics.Contains(value)) return Guidance.Answer(input);
            if (book.Cases.Count >= 50) return "This chat holds 50 cases. Use `packet` to see how to remove one.";
            active = new CaseFile { Number = book.Next++, Topic = value };
            book.Cases.Add(active);
            book.Active = active.Number;
        }
        else if (action == "open")
        {
            active = book.Cases.FirstOrDefault(c => c.Number.ToString(System.Globalization.CultureInfo.InvariantCulture) == value);
            if (active == null) return book.Index();
            book.Active = active.Number;
        }
        else if (active is null) return Guidance.Start;
        else if (input == "status") return Guidance.Status(active);
        else if (action is "reminder" or "remind" or "cancel" or "detach")
            return await CaseReminder.HandleAsync(active, action, value, owner, self, key, platform,
                () => AuthorizedAsync(platform, self, chat, owner, token), SaveAsync, token);
        else if (action is "packet" or "document" or "share" or "forget" or "research" or "guide" or "sent" or "accepted" or "returned")
        {
            var (code, preview) = Preview(active);
            if (input == "packet") return preview;
            var packet = Guidance.Packet(active);
            var fingerprint = Fingerprint(active, packet);
            if (action == "packet" || value != code) return "Use `packet` to review the current case and copy the exact command.";
            if (action == "forget")
            {
                if (active.Reminder != null) return "Use `reminder` to resolve the calendar link before removing this checklist.";
                book.Cases.Remove(active);
                book.Active = 0;
                await SaveAsync();
                return "Removed the working checklist. Chat, documents and historical revisions remain.";
            }
            if (action == "document")
            {
                if (active.Document is { } existing) return DocumentLink(context, existing);
                var draft = await platform.Artifacts.CreateAsync(new("Business Affairs · " + active.Label,
                    packet + "\n\n" + Guidance.Notice, "Report", "affairs-doc:" + fingerprint,
                    OriginConversationId: chat, StewardOrganizationUserId: owner), token);
                if (draft.Id == Guid.Empty) return "Check company documents. No document reference was returned.";
                active.Document = draft.Id;
                await SaveAsync();
                return DocumentLink(context, draft.Id);
            }
            if (action != "share")
            {
                try
                {
                    if (!await OwnerHandoff.TryApplyAsync(platform, active, action, packet, fingerprint, turn, token))
                        return "No change. Check the current `packet`, specialist review and source freshness. An invalid or mismatched reply cannot advance a case.";
                }
                catch (PlatformCapabilityException)
                {
                    return "I couldn't confirm the specialist response. Check the provider and grants or read the official page directly. Use `packet` for a fresh request.";
                }
                if (!await AuthorizedAsync(platform, self, chat, owner, token)) return PrivateOnly;
                active.Revision++;
                active.Document = null;
                await SaveAsync();
                return active.WorkspaceId != null ? Preview(active).Packet : Guidance.Status(active);
            }
            if (active.Review != null) return Guidance.Status(active);
            string[]? checks;
            try
            {
                var requestKey = AgentOperatingStateKey.Create("affairs-review:v1", new { fingerprint, turn });
                checks = await SpecialistReview.AskAsync(platform, active, requestKey, token);
            }
            catch (PlatformCapabilityException)
            {
                return "Specialist review is unconfirmed. Check the approved provider binding and grants. Your local packet remains available.";
            }
            if (checks == null) return "The specialist reply failed validation. Ask the operator to check the provider. Your checklist is unchanged.";
            if (!await AuthorizedAsync(platform, self, chat, owner, token)) return PrivateOnly;
            active.Review = checks;
            active.Revision++;
            active.Document = null;
        }
        else if (active.Outcome != null)
            return "This case has a reported submission. Check `packet` for follow-up or start a new case for corrections.";
        else if (active.Reminder != null && action is "due" or "clear")
            return "Use `reminder` to resolve the calendar link before changing this date.";
        else if (!active.Edit(action, value))
            return "No changes. Check the field and value for this case.\n" + Guidance.Status(active);

        await SaveAsync();
        return active.WorkspaceId != null && action == "share" ? Preview(active).Packet : Guidance.Status(active);

        string Fingerprint(CaseFile active, string packet) =>
            AgentOperatingStateKey.Create("packet:v1",
            new { context.InstallationId, key, active.Number, active.Revision, Version, packet, active.Capability, facts = SpecialistReview.Facts(active) });

        (string Code, string Packet) Preview(CaseFile active)
        {
            var packet = Guidance.Packet(active);
            var facts = SpecialistReview.Facts(active);
            var fingerprint = Fingerprint(active, packet);
            string code = fingerprint[^12..];
            string role = active.Topic == "formation" ? "Formation Coordinator" :
                active.IsIp ? "IP Records Specialist" : "Records Coordinator";
            var review = active.Review == null
                ? $"Send `share {code}` to ask the approved {role} provider about {active.Topic}. " +
                  $"Shared fields · {(facts.Length == 0 ? "topic only" : string.Join(", ", facts))} and an opaque request key."
                : "Specialist review recorded.";
            var document = active.Document is { } id ? DocumentLink(context, id) :
                $"Send `document {code}` to create a company draft of this packet under your stewardship. Company access rules apply.";
            return (code, $"{packet}\n\n{review}{OwnerHandoff.Preview(active, code)}\n\n{document}\n\nUse `forget {code}` to remove this working checklist. Chat, documents and historical revisions remain.");
        }

        async Task SaveAsync(bool intent = false)
        {
            if (!intent) book.Handled = book.Handled.TakeLast(127).Append(turn).ToList();
            saved = await platform.WriteOperatingStateAsync(new WriteAgentOperatingStateRequest<CaseBook>(
                key, "business-affairs.cases", 1, "Active", new Dictionary<string, string>(), [],
                turn.ToString("N"), [], Guid.Empty, book, saved?.Revision, intent ? $"affairs-pending:{turn:N}" : $"affairs:{turn:N}"), token);
        }
    }

    private static string DocumentLink(AgentRuntimeContext context, Guid id) =>
        $"[Open the company draft](/organizations/{context.BusinessId}/documents?artifact={id})";
}
