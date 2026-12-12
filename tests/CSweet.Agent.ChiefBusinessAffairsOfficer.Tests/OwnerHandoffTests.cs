using CSweet.Agent.SDK;
using CSweet.WorkManagement.Contracts;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CSweet.Agent.ChiefBusinessAffairsOfficer.Tests;

public sealed partial class OwnerTests
{
    [Theory]
    [InlineData("2020-01-01", "UTC", true)]
    [InlineData("2090-06-01", "Unknown/Example", true)]
    [InlineData("2090-06-01", "UTC", false)]
    public async Task PastInvalidOrUnauthorizedCalendarRequestsCreateNothing(string date, string zone, bool permitted)
    {
        platform.RegisterCapability<CalendarQuery, BusinessCalendarView>(CalendarCapabilities.Read, (_, _) =>
            Task.FromResult(new BusinessCalendarView(zone, 1, self, permitted, false, [], [])));
        await Say("start permit");
        await Say($"due {date} notice");
        var preview = await Say("reminder");
        var command = Regex.Match(preview, "remind [a-f0-9]{12}").Value;
        Assert.NotEmpty(command);
        Assert.Contains("future 09:00", await Say(command));
        Assert.Equal(2, Writes);
        Assert.DoesNotContain(platform.Calls, c => c.Capability == CalendarCapabilities.Create);
    }

    [Fact]
    public async Task AdvanceReminderKeepsLocalTimeAcrossDaylightSavingAndBindsLeadTime()
    {
        const string zone = "America/Los_Angeles";
        platform.RegisterCapability<CalendarQuery, BusinessCalendarView>(CalendarCapabilities.Read, (_, _) =>
            Task.FromResult(new BusinessCalendarView(zone, 1, self, true, false, [], [])));
        platform.RegisterCapability<CreateCalendarEventRequest, CalendarEventView>(CalendarCapabilities.Create, (request, _) =>
        {
            Assert.Equal(new DateTime(2030, 3, 6, 9, 0, 0), request.Event.StartLocal);
            Assert.Equal(zone, request.Event.TimeZoneId);
            return Task.FromResult(new CalendarEventView(Guid.NewGuid(), 1, self, request.Event, false, true));
        });
        await Say("start annual-report");
        await Say("due 2030-03-13 registry");
        Assert.Contains("1–30", await Say("reminder 31"));
        var preview = await Say("reminder 7");
        Assert.Contains("2030-03-06 at 09:00", preview);
        var command = Regex.Match(preview, "remind [a-f0-9]{12} 7").Value;
        Assert.NotEmpty(command);
        await Say(command[..^1] + "6");
        Assert.DoesNotContain(platform.Calls, c => c.Capability == CalendarCapabilities.Create);
        Assert.Contains("Scheduled", await Say(command));
        Assert.Single(platform.Calls, c => c.Capability == CalendarCapabilities.Create);
    }

    [Fact]
    public async Task EditedCalendarEventRequiresIndependentReconciliation()
    {
        CalendarEventView? current = null;
        var local = new DateTime(2090, 6, 1, 9, 0, 0);
        var start = new DateTimeOffset(local, TimeSpan.Zero);
        platform.RegisterCapability<CalendarQuery, BusinessCalendarView>(CalendarCapabilities.Read, (_, _) =>
            Task.FromResult(new BusinessCalendarView("UTC", 1, self, true, false, [],
                current == null ? [] : [new(current.Id, local, start, start.AddMinutes(10), current, current.Event)])));
        platform.RegisterCapability<CreateCalendarEventRequest, CalendarEventView>(CalendarCapabilities.Create, (request, _) =>
            Task.FromResult(current = new CalendarEventView(Guid.NewGuid(), 1, self, request.Event, false, true)));
        await Say("start agreement");
        await Say("due 2090-06-01 agreement");
        var command = Regex.Match(await Say("reminder"), "remind [a-f0-9]{12}").Value;
        Assert.Contains("Scheduled", await Say(command));
        var cancel = Regex.Match(await Say("reminder"), "cancel [a-f0-9]{12}").Value;
        current = current! with { Revision = 2 };
        await Say(cancel);
        var preview = await Say("reminder");
        Assert.Contains("changed", preview);
        Assert.DoesNotContain(platform.Calls, c => c.Capability == CalendarCapabilities.Cancel);
        Assert.Contains("link removed", await Say(Regex.Match(preview, "detach [a-f0-9]{12}").Value));
        Assert.Contains("No date recorded", await Say("clear date"));
        Assert.Single(platform.Calls, c => c.Capability == CalendarCapabilities.Create);
    }

    [Fact]
    public async Task PublicLookupCannotOverrideAConcurrentCorrection()
    {
        platform.RegisterCapability<JsonElement, object>("business-affairs.official-source.v1", async (request, _) =>
        {
            Assert.Equal("de", request.GetProperty("source").GetString());
            await Say("state CA");
            return new { source = "de", heading = "How to Form a New Business Entity", match = "Registered Agent",
                sha256 = new string('a', 64), checkedAt = DateTimeOffset.UtcNow };
        });
        await Say("start formation");
        await Say("state DE");
        await Say("structure llc");
        Assert.Contains("checklist changed", await Say("research " + await Code()));
        var packet = await Say("packet");
        Assert.Contains("source code `ca`", packet);
        Assert.DoesNotContain("Public source checked", packet);
        Assert.Equal(4, Writes);
    }

    [Theory]
    [InlineData("license")]
    [InlineData("governance")]
    [InlineData("privacy")]
    [InlineData("agreement")]
    [InlineData("formation")]
    [InlineData("patent")]
    public async Task IneligibleOrIncompleteCasesNeverDiscloseAQuery(string topic)
    {
        await Say("start " + topic);
        var code = await Code();
        await Say("research " + code);
        await Say("guide " + code);
        await Say("sent " + code);
        Assert.Equal(1, Writes);
        Assert.DoesNotContain(platform.Calls, c => c.Capability.StartsWith("business-affairs."));
    }
}
