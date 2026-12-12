using System.Globalization;
using System.Text.Json.Serialization;

namespace CSweet.Agent.ChiefBusinessAffairsOfficer;

// Only closed choices, dates and opaque identifiers belong in the working file.
internal sealed class CaseBook
{
    public int Next { get; set; } = 1;
    public int Active { get; set; }
    public List<CaseFile> Cases { get; set; } = [];
    public List<Guid> Handled { get; set; } = [];
    public CaseFile? Current() => Cases.Find(x => x.Number == Active);

    public string Index() => Cases.Count == 0 ? "No checklists yet. " + Guidance.Start :
        "Your checklists\n" + string.Join("\n", Cases.OrderBy(c => c.Due ?? DateOnly.MaxValue)
            .ThenBy(c => c.Number).Select(c => $"- {c.Label}{(c.Number == Active ? " (active)" : "")}" +
                (c.Due is { } date ? $" · owner date {date:yyyy-MM-dd}" : ""))) +
        "\nUse `open 1` to switch to case 1.";
}

internal sealed class CaseFile
{
    public required int Number { get; init; }
    public required string Topic { get; init; }
    public Guid? WorkspaceId { get; init; }
    public int Revision { get; set; } = 1;
    public string? State { get; set; }
    public string? Structure { get; set; }
    public string? Applicant { get; set; }
    public string? Disclosed { get; set; }
    public DateOnly? Due { get; set; }
    public string? Source { get; set; }
    public List<string> Have { get; init; } = [];
    public string[]? Review { get; set; }
    public Guid? Document { get; set; }

    public PageCheck? Check { get; set; }
    public string? PathCode { get; set; }
    public string? Outcome { get; set; }
    public CaseReminder? Reminder { get; set; }
    public int ReminderGeneration { get; set; }

    [JsonIgnore] public string Label => $"Case {Number} · {Topic} · v{Revision}";
    [JsonIgnore] public bool IsIp => Topic is "patent" or "copyright" or "trademark" or "license";
    [JsonIgnore] public string Capability => Topic == "formation" ? "business-affairs.formation-checklist.v1" :
        IsIp ? "business-affairs.ip-inventory.v1" : "business-affairs.record-checklist.v1";

    public static readonly string[] Topics = ["formation", "patent", "copyright", "trademark", "license",
        "permit", "annual-report", "agreement", "governance", "privacy"];
    private static readonly HashSet<string> States = new(("al ak az ar ca co ct de dc fl ga hi id il in ia ks ky la me md ma mi " +
        "mn ms mo mt ne nv nh nj nm ny nc nd oh ok or pa ri sc sd tn tx ut vt va wa wv wi wy").Split(' '));

    public string[] Evidence() => Topic switch
    {
        "formation" => Structure switch
        {
            "sole" => ["name", "location", "permits", "tax-ids"],
            "llc" => ["name", "location", "members", "agent", "permits", "tax-ids"],
            "corporation" => ["name", "location", "directors", "shares", "agent", "permits", "tax-ids"],
            "partnership" => ["name", "location", "partners", "permits", "tax-ids"],
            _ => ["name", "location"]
        },
        "patent" => ["contributors", "timeline", "description", "drawings", "references", "agreements"],
        "trademark" => ["mark", "goods", "examples", "timeline", "references"],
        "copyright" => ["work", "creators", "publication", "agreements"],
        "license" => ["asset", "source", "terms", "permissions", "attribution"],
        "permit" => ["agency", "location", "instructions", "receipt"],
        "annual-report" => ["agency", "instructions", "receipt"],
        "agreement" => ["copy", "parties", "notice", "renewal"],
        "governance" => ["agenda", "minutes", "decisions", "approvals"],
        "privacy" => ["data-types", "purposes", "recipients", "retention"],
        _ => throw new InvalidOperationException("Unknown case type.")
    };

    // Return true only on a change. No selection can be inferred from a question.
    public bool Edit(string field, string value)
    {
        switch (field)
        {
            case "state" when Topic == "formation" && States.Contains(value) && State != value.ToUpperInvariant():
                State = value.ToUpperInvariant();
                Have.Clear();
                break;
            case "structure" when Topic == "formation" &&
                value is "sole" or "llc" or "corporation" or "partnership" && Structure != value:
                Structure = value;
                Have.Clear();
                break;
            case "applicant" when Topic == "patent" && value is "individual" or "company" or "unknown" && Applicant != value:
                Applicant = value;
                break;
            case "disclosed" when Topic == "patent" && value is "yes" or "no" or "unknown" && Disclosed != value:
                Disclosed = value;
                break;
            case "have" when Evidence().Contains(value) && !Have.Contains(value):
                Have.Add(value);
                break;
            case "missing" when Have.Remove(value):
                break;
            case "due" when !IsIp && Topic != "formation":
                var parts = value.Split(' ');
                if (parts.Length != 2 || parts[1] is not ("notice" or "agreement" or "calendar" or "registry") ||
                    !DateOnly.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
                    date == default || (Due == date && Source == parts[1])) return false;
                (Due, Source) = (date, parts[1]);
                break;
            case "clear" when value == "date" && Due.HasValue:
                (Due, Source) = (null, null);
                break;
            default: return false;
        }
        Revision++;
        Document = null;
        Review = null;
        Check = null;
        PathCode = null;
        return true;
    }
}
