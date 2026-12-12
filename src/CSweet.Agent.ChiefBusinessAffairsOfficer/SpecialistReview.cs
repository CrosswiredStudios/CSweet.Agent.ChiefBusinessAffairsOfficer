using CSweet.Agent.SDK;
using System.Text.Json;

namespace CSweet.Agent.ChiefBusinessAffairsOfficer;

// This is the complete provider boundary. A reviewer gets no contact, document,
// conversation, full date, company name, free text or signing authority.
internal sealed record ReviewRequest(string IdempotencyKey, string Topic, string[] Facts);

internal static class SpecialistReview
{
    private static readonly Dictionary<string, string> Prompts = new()
    {
        ["permits"] = "Check the issuing offices for activity-specific licenses and local permits.",
        ["technical"] = "Collect dated descriptions, diagrams and prototype records offline for a patent practitioner.",
        ["mark"] = "Gather the exact mark as used and an inventory of associated goods or services.",
        ["attribution"] = "Keep the credited names and attribution instructions with each asset.",
        ["references"] = "List the public references already known to you. Ask a professional about searches and interpretation.",
        ["publication"] = "Keep an original copy with dated creation and publication records.",
        ["privacy"] = "Map each data category to its purpose and recipients without listing personal data.",
        ["notice"] = "Identify the parties and notice instructions in the signed copy for review.",
        ["location"] = "List operating locations privately and check each relevant state and local office.",
        ["name"] = "Check name availability and any local trade name process with the issuing offices.",
        ["agent"] = "Check the state's registered agent instructions and collect confirmation offline.",
        ["governance"] = "Gather the governing records and check which approvals are documented.",
        ["tax-ids"] = "Check official tax registration instructions with your tax professional. Keep IDs offline.",
        ["contributors"] = "Collect a dated history of human contributions for professional review.",
        ["disclosure"] = "Gather dates of demonstrations, publications and offers for prompt practitioner review.",
        ["representation"] = "Confirm applicant identity and representation with a registered patent practitioner.",
        ["rights"] = "Collect source copies and permission records. Bring uncertainty about ownership to an attorney.",
        ["examples"] = "Gather dated examples and version history offline.",
        ["source"] = "Locate the original dated notice or record and confirm the issuing organization.",
        ["renewal"] = "Compare the date against the original and confirm who is responsible for follow-up.",
        ["receipt"] = "Keep a separate copy of the receipt and any later response from the agency.",
        ["retention"] = "Inventory who holds the records, what is retained and where the retention instructions are kept."
    };

    private static string[] Allowed(string topic) => topic switch
    {
        "formation" => ["location", "name", "agent", "governance", "tax-ids", "permits", "receipt"],
        "patent" => ["contributors", "disclosure", "representation", "rights", "examples", "technical", "references"],
        "copyright" => ["contributors", "publication", "rights"],
        "license" => ["rights", "examples", "attribution"],
        "trademark" => ["mark", "examples", "references", "rights"],
        "permit" or "annual-report" => ["source", "renewal", "receipt"],
        "governance" => ["source", "governance", "retention"],
        "agreement" => ["source", "renewal", "notice"],
        "privacy" => ["privacy", "retention"],
        _ => []
    };

    public static string[] Facts(CaseFile file)
    {
        List<string> facts = [];
        if (file.State != null) facts.Add("state=" + file.State);
        if (file.Structure != null) facts.Add("structure=" + file.Structure);
        if (file.Applicant != null) facts.Add("applicant=" + file.Applicant);
        if (file.Disclosed != null) facts.Add("disclosed=" + file.Disclosed);
        if (file.Source != null) facts.Add("source=" + file.Source);
        facts.AddRange(file.Have.Order(StringComparer.Ordinal).Select(e => "have=" + e));
        return facts.ToArray();
    }

    public static async Task<string[]?> AskAsync(PlatformCapabilityClient platform, CaseFile file, string key, CancellationToken token)
    {
        var result = await platform.InvokeAsync<ReviewRequest, JsonElement>(file.Capability,
            new(key, file.Topic, Facts(file)), token);
        if (result.ValueKind != JsonValueKind.Object || result.EnumerateObject().Count() != 1 ||
            !result.TryGetProperty("checks", out var checks) || checks.ValueKind != JsonValueKind.Array ||
            checks.GetArrayLength() is < 1 or > 3) return null;
        var allowed = Allowed(file.Topic);
        List<string> codes = [];
        foreach (var check in checks.EnumerateArray())
        {
            if (check.ValueKind != JsonValueKind.String || check.GetString() is not { } code ||
                !allowed.Contains(code) || codes.Contains(code) ||
                code == "agent" && file.Structure is not ("llc" or "corporation")) return null;
            codes.Add(code);
        }
        return codes.ToArray();
    }

    public static string Render(string[] checks) => string.Join("\n", checks.Select(code => "- " + Prompts[code]));
}
