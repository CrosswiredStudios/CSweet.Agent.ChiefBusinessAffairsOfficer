using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CSweet.Agent.SDK;

namespace CSweet.Agent.ChiefBusinessAffairsOfficer;

internal sealed record PageCheck(string Source, string Hash, DateTimeOffset CheckedAt);

internal static class OwnerHandoff
{
    private sealed record Page(string Url, string Heading, string Match);
    private static readonly Dictionary<string, Page> Pages = new()
    {
        ["us"] = new("https://www.sba.gov/counseling/launch-your-business/", "Launch your business", "Register your business"),
        ["ca"] = new("https://www.sos.ca.gov/business-programs/business-entities", "Business Entities", "Name Reservations"),
        ["de"] = new("https://corp.delaware.gov/howtoform/", "How to Form a New Business Entity", "Registered Agent"),
        ["wy"] = new("https://sos.wyo.gov/Business/Default.aspx", "Business & UCC Center", "Registered Agent Information"),
        ["patent"] = new("https://www.uspto.gov/patents/basics/patent-process-overview", "How to apply for a patent", "Patent Center"),
        ["trademark"] = new("https://www.uspto.gov/trademarks/basics", "Trademark basics", "Trademark examples"),
        ["copyright"] = new("https://www.copyright.gov/registration/", "Registration Portal", "Electronic Copyright Office"),
        ["permit"] = new("https://www.sba.gov/counseling/launch-your-business/", "Launch your business", "Apply for licenses and permits"),
        ["annual-report"] = new("https://www.sba.gov/counseling/manage-your-business/", "Manage your business", "Stay legally compliant")
    };

    private static string? Procedure(CaseFile file) => file.Topic switch
    {
        "formation" when file.State != null => file.Structure,
        "patent" => file.Applicant,
        "trademark" or "copyright" or "annual-report" or "permit" => file.Topic,
        _ => null
    };

    private static string Source(CaseFile file) => file.Topic switch
    {
        "formation" when file.State is "CA" or "DE" or "WY" && file.Structure is "llc" or "corporation"
            => file.State.ToLowerInvariant(),
        "formation" => "us",
        _ => file.Topic
    };

    private static readonly Dictionary<string, string> Actions = new()
    {
        ["registry"] = "Open the state registry link above. Locate the creation instructions for your selected structure. Compare the name, agent, organizer and supporting records with your private originals.",
        ["local"] = "Use the SBA directory to identify your state and local offices. Check trade name, registration and permit instructions directly. Do not assume there is an entity formation form.",
        ["practitioner"] = "Take the private packet to a registered patent practitioner to confirm applicant status and representation before proceeding. [USPTO representation guidance](https://www.uspto.gov/web/offices/pac/mpep/s401.html)",
        ["patent-center"] = "Review the USPTO application guide with a registered practitioner. Check eligibility, account access and submission format before using Patent Center. Discuss prior disclosures promptly.",
        ["mark"] = "Confirm representation, clearance and the filing basis with an attorney. Follow the USPTO guide for current application instructions, goods or services and examples.",
        ["work"] = "Use the Copyright Office portal to check the application category, authorship, publication and deposit instructions with a professional.",
        ["issuer"] = "Compare the original notice with the issuing office's current renewal instructions. Confirm the record, period and due date directly with that office. The SBA overview is general."
    };

    public static string Render(CaseFile file)
    {
        if (file.Check is not { } check) return "";
        var page = Pages[check.Source];
        var result = $"\n\nPublic source checked {check.CheckedAt.UtcDateTime:yyyy-MM-dd HH:mm} UTC · [{page.Heading}]({page.Url})" +
            $"\nMatched “{page.Match}” · SHA-256 `{check.Hash}`. This is a page match only. Recheck current instructions and applicability.";
        if (file.PathCode != null)
            result += "\n\nOwner handoff\n1. " + Actions[file.PathCode] +
                "\n2. Confirm authority, current form, exact contents and fees independently. Only an authorized person should sign, pay and submit through the official channel." +
                "\n3. Store the receipt and later decision privately. If confirmation is missing, check directly before trying again." + Worksheet(file);
        if (file.Outcome != null)
            result += $"\nOwner-reported progress · {file.Outcome}. No agency verification. This is not proof of standing or rights.";
        return result;
    }

    private static string Worksheet(CaseFile file)
    {
        // Leave private values blank. Keep a separate local copy for the authorized filer.
        var fields = Procedure(file) switch
        {
            "llc" => "Proposed name | principal office | registered agent and consent | organizer | members and management",
            "corporation" => "Proposed name | principal office | agent | incorporator | initial directors | share details for review",
            "sole" => "Business name in use | trade name office | local activity | permits | tax registration contacts",
            "partnership" => "Names and roles | operating locations | agreement location | trade name | agency contacts",
            "individual" or "company" or "unknown" => "Private invention reference | contributors and dates | disclosure timeline | drawings and description versions | prior filings | assignment records | practitioner questions",
            "trademark" => "Mark as used | goods and services | first use records | dated examples | clearance questions",
            "copyright" => "Work version | creators | publication history | rights records | deposit copy",
            _ => "Issuing office | record reference | reporting period | source notice | responsible person"
        };
        return "\n\n### Private worksheet\nCopy these headings offline. Keep actual values outside chat and shared drafts. Confirm which fields apply.\n" +
            string.Join("\n", fields.Split(" | ").Select(field => "- " + field + " ______")) +
            "\n- Official instructions and form version ______\n- Authorized signer and review date ______" +
            "\n- Confirmed fee and payment receipt location ______\n- Agency reference and response location ______";
    }

    public static string Preview(CaseFile file, string code)
    {
        if (file.Outcome == "sent")
            return $"\n\nAfter checking the agency response, record your report with `accepted {code}` or `returned {code}`. Keep the notice offline.";
        if (file.Outcome != null) return "\n\nStart a new case for a correction or another submission.";
        if (Procedure(file) is not { } procedure)
            return file.Topic is "formation" or "patent" ? "\n\nSelect the state and structure for formation or the applicant category for a patent to see research options." : "";
        var source = Source(file);
        var page = Pages[source];
        var preview = $"\n\nUse `research {code}` to send only the source code `{source}` and an opaque key to Public Research. " +
            $"It will request [{page.Heading}]({page.Url}). A new check replaces the previous handoff.";
        if (file.PathCode != null && !Fresh(file))
            preview += "\nThe source check is older than 24 hours. Refresh before relying on this handoff.";
        if (file.PathCode != null)
            return preview + $"\nAfter submitting separately, record your own report with `sent {code}`. This sends nothing to an agency.";
        if (file.Review == null || !Fresh(file))
            return preview + "\nA filing guide needs the specialist review and a matching page check from the last 24 hours.";
        return preview + $"\nUse `guide {code}` to ask Filing Coordination for steps. Sends procedure `{procedure}`, source `{source}`, packet and page hashes and an opaque key. No documents or filing authority.";
    }

    private static bool Fresh(CaseFile file) => file.Check is { } check && check.Source == Source(file) &&
        (DateTimeOffset.UtcNow - check.CheckedAt).TotalHours is >= -0.0167 and <= 24;

    private static string? Field(JsonElement value, string key) =>
        value.TryGetProperty(key, out var item) && item.ValueKind == JsonValueKind.String ? item.GetString() : null;

    // Mutations apply only to the deserialized snapshot. The caller rechecks authority and uses CAS.
    public static async Task<bool> TryApplyAsync(PlatformCapabilityClient platform, CaseFile file,
        string action, string packet, string fingerprint, Guid turn, CancellationToken token)
    {
        if (Procedure(file) is not { } procedure) return false;
        var source = Source(file);
        if (action is "sent" or "accepted" or "returned")
        {
            if (file.PathCode == null || (action == "sent" ? file.Outcome != null : file.Outcome != "sent")) return false;
            file.Outcome = action;
            return true;
        }
        if (file.Outcome != null) return false;
        if (action == "research")
        {
            var page = Pages[source];
            var key = AgentOperatingStateKey.Create("public:v1", new { fingerprint, turn, source });
            var result = await platform.InvokeAsync<object, JsonElement>("business-affairs.official-source.v1",
                new { idempotencyKey = key, source }, token);
            if (result.ValueKind != JsonValueKind.Object || result.EnumerateObject().Count() != 5 ||
                Field(result, "source") != source || Field(result, "heading") != page.Heading ||
                Field(result, "match") != page.Match || Field(result, "sha256") is not { Length: 64 } hash ||
                !hash.All(char.IsAsciiHexDigitLower) || !result.TryGetProperty("checkedAt", out var time) ||
                time.ValueKind != JsonValueKind.String || !time.TryGetDateTimeOffset(out var checkedAt) ||
                (DateTimeOffset.UtcNow - checkedAt).TotalMinutes is < -1 or > 10) return false;
            file.Check = new(source, hash, checkedAt);
            file.PathCode = null;
            return true;
        }
        if (action != "guide" || file.Review == null || file.PathCode != null || !Fresh(file)) return false;
        var sourceHash = file.Check!.Hash;
        var packetHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(packet)));
        // A provider inbox can retain a terminal failure. Replays share a key and a new owner request can recover.
        var guideKey = AgentOperatingStateKey.Create("guide:v1", new { fingerprint, turn });
        var guide = await platform.InvokeAsync<object, JsonElement>("business-affairs.filing-guide.v1",
            new { idempotencyKey = guideKey, source, procedure, packetHash, sourceHash }, token);
        if (!Fresh(file) || guide.ValueKind != JsonValueKind.Object || guide.EnumerateObject().Count() != 3 ||
            Field(guide, "packetHash") != packetHash || Field(guide, "sourceHash") != sourceHash ||
            !guide.TryGetProperty("steps", out var steps) || steps.ValueKind != JsonValueKind.Array ||
            steps.GetArrayLength() != 3 || steps.EnumerateArray().Any(s => s.ValueKind != JsonValueKind.String) ||
            steps[1].GetString() != "verify" || steps[2].GetString() != "receipt") return false;
        var path = steps[0].GetString();
        var appropriate = path switch
        {
            "practitioner" => source == "patent" && procedure is "company" or "unknown",
            "patent-center" => source == "patent" && procedure == "individual",
            "registry" => source is "de" or "ca" or "wy",
            "local" => source == "us",
            "mark" => source == "trademark",
            "work" => source == "copyright",
            "issuer" => source is "annual-report" or "permit",
            _ => false
        };
        if (!appropriate) return false;
        file.PathCode = path;
        return true;
    }
}
