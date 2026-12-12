using CSweet.Agent.SDK;
using CSweet.WorkManagement.Contracts;

namespace CSweet.Agent.ChiefBusinessAffairsOfficer;

internal sealed record CaseReminder(string Key, string Zone, Guid? EventId = null, long Revision = 0, int DaysBefore = 0)
{
    public static string Status(CaseFile file) => file.Reminder switch
    {
        { EventId: null } => "\nReminder unconfirmed. Use `reminder` to reconcile it before editing the date.",
        { } scheduled => $"\nCalendar reference saved for {file.Due!.Value.AddDays(-scheduled.DaysBefore):yyyy-MM-dd} at 09:00 ({scheduled.Zone}). Use `reminder` to check or cancel it.",
        _ when file.Due.HasValue => "\nUse `reminder` for a same-day alert or `reminder 7` for a week ahead (1–30 days).",
        _ => ""
    };

    public static async Task<string> HandleAsync(CaseFile file, string action, string value, Guid owner, Guid self,
        string bookKey, PlatformCapabilityClient platform, Func<Task<bool>> authorize, Func<bool, Task> save, CancellationToken token)
    {
        if (file.Due is not { Year: >= 1900 and <= 2200 } due)
            return "First record a date on an ongoing checklist within the calendar range (1900–2200).";
        var reminder = file.Reminder;
        var days = reminder?.DaysBefore ?? 0;
        if ((action == "reminder" && value != "") || (action == "remind" && value.Contains(' ')))
        {
            var parts = value.Split(' ', 2);
            if (!int.TryParse(parts[^1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture,
                    out var lead) || lead is < 1 or > 30 || reminder != null && reminder.DaysBefore != lead)
                return "Use `reminder` to check any existing event. For a new alert choose 1–30 days ahead.";
            days = lead;
            value = action == "remind" ? parts[0] : "";
        }
        // Subtract local calendar days so an intervening daylight saving change keeps the same wall time.
        var local = due.AddDays(-days).ToDateTime(new TimeOnly(9, 0));
        var anchor = new DateTimeOffset(local, TimeSpan.Zero);
        var calendar = await platform.Calendar.ReadAsync(new(anchor.AddDays(-1), anchor.AddDays(1)), token);
        if (calendar.ActorId != self) return "I couldn't verify the Calendar account.";
        var zoneId = reminder?.Zone ?? calendar.TimeZoneId;
        var title = $"Review paperwork · #{file.Number}";
        var key = reminder?.Key ?? AgentOperatingStateKey.Create("affairs-calendar:v1",
            new { bookKey, file.Number, file.Revision, due, days, zoneId, file.ReminderGeneration });
        var code = key[^12..];
        var command = days == 0 ? $"remind {code}" : $"remind {code} {days}";
        var description = $"{file.Label} · {local:yyyy-MM-dd} at 09:00 ({zoneId}) for the recorded date {due:yyyy-MM-dd}.";
        var occurrence = reminder?.EventId is { } eventId
            ? calendar.Occurrences.FirstOrDefault(x => x.EventId == eventId) : null;
        var unchanged = occurrence != null && occurrence.Series.OwnerOrganizationUserId == self &&
            !occurrence.Series.Cancelled && occurrence.Series.CanEdit && occurrence.Series.Revision == reminder!.Revision &&
            occurrence.Event.StartLocal == local && occurrence.Event.TimeZoneId == zoneId &&
            occurrence.Event.Title == title && occurrence.Event.AttendeeIds is [var recipient] && recipient == owner;
        if (action == "reminder" && value == "")
        {
            if (unchanged) return $"On Calendar · {description} Use `cancel {code}` to cancel this event.";
            var detach = $"Check Calendar first. Use `detach {code}` to remove only this link. An existing event can still send a reminder.";
            if (reminder?.EventId != null) return "The event was changed or is no longer visible. " + detach;
            if (reminder != null) return $"Unconfirmed · {description} Use `{command}` to retry the original request. " + detach;
            return $"{description} Use `{command}` to create “{title}” on the shared business calendar with you as attendee and one alert at the start. The event title, time and attendees are visible to the business. Verify the original date independently.";
        }
        if (value != code) return "Use `reminder` to preview the current date and command.";
        if (action == "detach" && reminder != null && !unchanged)
        {
            file.Reminder = null;
            file.ReminderGeneration++;
            await save(false);
            return "Calendar link removed. Check Calendar for any remaining event.";
        }
        if (action == "cancel" && unchanged)
        {
            if (!await authorize()) return "Calendar change stopped. Check CEO access.";
            var cancelled = await platform.Calendar.CancelAsync(new(occurrence!.EventId, reminder!.Revision), token);
            if (!cancelled.Cancelled || cancelled.Id != reminder.EventId) return "Check Calendar before making another change.";
            file.Reminder = null;
            file.ReminderGeneration++;
            await save(false);
            return "Calendar reminder cancelled. Your recorded date is unchanged.";
        }
        if (action != "remind" || reminder?.EventId != null) return "Use `reminder` to check Calendar first.";
        if (!calendar.CanCreate || !TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var zone) ||
            zone.IsInvalidTime(local) || zone.IsAmbiguousTime(local) ||
            TimeZoneInfo.ConvertTimeToUtc(local, zone) <= DateTime.UtcNow)
            return "Choose a future 09:00 in the business time zone and confirm Calendar permissions.";
        if (!await authorize()) return "Calendar change stopped. Check CEO access.";
        if (reminder == null)
        {
            // Persist the intent before dispatch. A lost response reuses Calendar's creation key.
            file.Reminder = new(key, zoneId, DaysBefore: days);
            await save(true);
        }
        var series = await platform.Calendar.CreateAsync(new(new(title, local, local.AddMinutes(10),
            zoneId, AttendeeIds: [owner], ReminderMinutes: [0]), key), token);
        if (series.Cancelled || series.Id == Guid.Empty || series.OwnerOrganizationUserId != self ||
            series.Event.Title != title || series.Event.StartLocal != local || series.Event.TimeZoneId != zoneId ||
            series.Event.AttendeeIds is not [var attendee] || attendee != owner ||
            series.Event.ReminderMinutes is not [0] || series.Event.Recurrence != null || series.Event.Work != null)
            return "Reminder unconfirmed. Use `reminder` and check Calendar before retrying.";
        file.Reminder = new(key, zoneId, series.Id, series.Revision, days);
        await save(false);
        return "Scheduled on Calendar · " + description;
    }
}
