using System.Text.RegularExpressions;

namespace CSweet.Agent.ChiefBusinessAffairsOfficer;

internal static class Guidance
{
    public const string Notice = "AI self-help only. I cannot give legal advice, sign, pay or file. Keep identifiers, credentials and invention details out of chat.";
    public const string Start = "Send `start formation`, `start patent` or `start permit`. Use `help` for other topics.";
    public const string Help = """
        I can help you organize a US business setup, prepare IP records or track a date from your paperwork.
        - Ask “How does an LLC differ from a sole proprietorship?” or “How do I prepare for a patent?”
        - For a public question only, `ask ai` followed by your question sends it to the configured model to pick a guide. Keep private details out.
        - Use `start` with formation, patent, copyright, trademark, license, permit, annual-report, agreement, governance or privacy.
        - Use `cases`, `open 1`, `status` or `packet`. To correct an evidence flag use `missing` followed by its name.
        - Use the commands in `packet` for a specialist review, public source check and filing guide. Use `reminder` to preview a calendar alert for a recorded date.
        Only record whether you have something. Keep the underlying materials offline. Chat and company documents have their own retention rules.
        """;
    public const string Sba = "[SBA business setup guide](https://www.sba.gov/counseling/launch-your-business/)";
    public const string Patents = "[USPTO patent process](https://www.uspto.gov/patents/basics/patent-process-overview)";
    public const string Representation = "[USPTO representation rules](https://www.uspto.gov/web/offices/pac/mpep/s401.html)";
    private const string Comparison = """
        US business structures
        - Sole proprietorship — one owner. It can arise without forming a separate entity. Check local trade name and permit rules.
        - Partnership — two or more owners. Registration and liability depend on the partnership type.
        - LLC — members own a state-formed entity. Check the state's organization documents and registered agent instructions.
        - Corporation — shareholders own a separate entity. Review incorporation, stock and governance records.
        I can compare published information. You choose the structure and jurisdiction. Discuss liability and tax choices with a licensed attorney and tax professional.
        """ + "\n" + Sba + "\nUse `start formation` for a checklist.";
    private const string PatentHelp = """
        Keep a private timeline, contributor notes, drawings, technical description, known references and agreements together offline. Bring any previous publication, sale or demonstration dates to a registered patent practitioner promptly.
        The USPTO allows eligible individuals to represent themselves. A company that is the applicant must use a patent practitioner. I can organize the evidence inventory. I cannot establish patentability or inventorship, draft claims or represent an applicant.
        """ + "\n" + Patents + " · " + Representation + "\nUse `start patent` for a checklist.";

    public static string Topic(string label) => label switch
    {
        "structures" => Comparison,
        "registration" => "Collect your chosen structure and operating locations. Check the state business registry and city or county licensing office for requirements and fees. Keep copies and receipts. Use `start formation` to organize the records.\n" + Sba,
        "patents" => PatentHelp,
        "brands" => "Gather the mark, associated goods or services and dated examples offline. Ask an attorney about clearance. Use `start trademark`. [USPTO trademark basics](https://www.uspto.gov/trademarks/basics)",
        "creative" => "Keep a copy of the work, creation history, credits and permission records offline. Use `start copyright` or `start license`. [US Copyright Office](https://www.copyright.gov/registration/)",
        "records" => "Use `start agreement`, `start annual-report`, `start permit` or `start governance`. Copy a date with its source. Review dates with `cases`. Use `reminder` to preview an optional calendar alert.",
        "privacy" => "Use `start privacy` to inventory data categories, purposes, recipients and retention instructions without listing personal information.",
        "professional" => "A licensed attorney can advise on your circumstances. Bring the relevant paperwork and any deadlines promptly. For patent representation, consult a registered patent practitioner.",
        _ => Help
    };

    public static string Ein(string task) => task switch
    {
        "recover" => "Check earlier IRS correspondence and business records before making a new application. " +
            "If you need confirmation of a number already assigned, check the [IRS recovery options](https://www.irs.gov/businesses/employer-identification-number) including Letter 147C. " +
            "Use EIN & tax IDs to record the result privately. Never paste the number or confirmation here.",
        "alternatives" => "If online application is unavailable, review the [IRS application options](https://www.irs.gov/businesses/employer-identification-number) and " +
            "[Form SS-4 instructions](https://www.irs.gov/instructions/iss4). Confirm the correct method for your location. If the outcome is uncertain, check with the IRS before applying again.",
        _ => """
            ### Prepare for an employer identification number
            1. Check whether a number already exists and [whether you need an EIN](https://www.irs.gov/businesses/employer-identification-number). For a new LLC or corporation, complete state formation first.
            2. Gather the registered name, address, structure, start date, principal activity and responsible party information privately. Check eligibility to use the online tool. A third-party designee needs signed authorization.
            3. Apply directly through the [free IRS service](https://www.irs.gov/businesses/small-businesses-self-employed/get-an-employer-identification-number) in one session. Enter personal identifiers only with the IRS.
            4. Save the confirmation letter. In Business Affairs, record issuance and store the letter in restricted Documents. If you are unsure whether the request succeeded, check with the IRS before applying again.
            """
    };

    public static string Answer(string text)
    {
        bool Has(string pattern) => Regex.IsMatch(text, @"\b(?:" + pattern + @")\b", RegexOptions.CultureInvariant);
        if (Has("lawsuit|sued|subpoena|cease and desist|dispute|enforceable|infringement|negotiate|litigation|summons|breach"))
            return "Bring the notice, any deadlines and related documents to a licensed attorney promptly. I cannot interpret or respond to a dispute.";
        if (Has("ein|employer identification number|ss-4")) return Ein(Has("lost|recover|missing") ? "recover" : "prepare");
        if (Has("patent(s|able|ability)?|invention|prior art|claims?|inventorship")) return PatentHelp;
        if (Has("trademarks?|copyrights?|licensing|ip|intellectual property"))
            return "Organize copies, dates, creators and permissions offline. I cannot determine ownership or clear a name. Use `start trademark`, `start copyright`, `start license` or `start patent`.\n" +
                "[USPTO trademark basics](https://www.uspto.gov/trademarks/basics) · [US Copyright Office](https://www.copyright.gov/registration/)";
        if (Has("compare|formation|structures?|business|entity|llcs?|sole proprietorships?|partnerships?|corporations?|incorporate|register")) return Comparison;
        if (Has("agreement|contract|permit|renewal|annual report|governance|privacy"))
            return "I can index the records and a date you supply. Ask a licensed attorney to interpret terms or obligations. " + Start;
        return Help;
    }

    public static string Instructions(CaseFile c) => c.Topic switch
    {
        "formation" => $"US state or DC · {c.State ?? "unknown"} · structure · {c.Structure ?? "undecided"}\n" +
            "Set your choices with `state CA` (use your two-letter code) and `structure sole|partnership|llc|corporation`. Changing either clears the evidence flags. Use `compare` for a neutral overview.\n" +
            (c.Structure == "sole" ? "A separate formation filing may be unnecessary. Check trade name, local permits and tax registration.\n" :
                "Check the state office for instructions, accepted forms and fees. Confirm local permits and tax registrations separately. Keep the receipt and any agency response.\n") +
            Sba + (c.State switch
            {
                "CA" => " · [California](https://www.sos.ca.gov/business-programs/business-entities)",
                "DE" => " · [Delaware](https://corp.delaware.gov/howtoform/)",
                "WY" => " · [Wyoming](https://sos.wyo.gov/Business/Default.aspx)",
                _ => " · Confirm current details directly with your state and locality."
            }),
        "patent" => $"Applicant · {c.Applicant ?? "unset"} · prior public disclosure · {c.Disclosed ?? "unset"}\n" +
            "Use `applicant individual|company|unknown` and `disclosed yes|no|unknown`.\n" +
            (c.Applicant == "company" ? "A company applicant must use a patent practitioner. " : "Confirm applicant identity and representation before proceeding. ") +
            (c.Disclosed != "no" ? "Discuss any disclosure, sales or timing uncertainty with a registered patent practitioner promptly. " : "") +
            "Keep all technical material offline. Ask a practitioner about claims, inventorship and deadlines.\n" + Patents + " · " + Representation,
        "trademark" => "Keep the mark, goods or services and usage records offline. Discuss clearance with a licensed attorney. [USPTO](https://www.uspto.gov/trademarks/basics)",
        "copyright" => "Organize creation and publication records offline for review. [US Copyright Office](https://www.copyright.gov/registration/)",
        "license" => "Index the asset source and permission evidence. Have a qualified reviewer interpret the terms before use.",
        _ => (c.Due is { } date ? $"Owner-reported date · {date:yyyy-MM-dd} · source · {c.Source}" : "No date recorded.") +
            "\nCopy a date from your records with `due YYYY-MM-DD notice|agreement|calendar|registry` or `clear date`. Only explicitly scheduled calendar events send reminders. Verify timing with the original source."
    };

    // The saved document is built from exactly the same preparation sheet shown in the preview.
    public static string Packet(CaseFile c) => Summary(c) + "\n\n### Next steps for owner review\n" +
        (c.Topic switch
        {
            "formation" => """
                1. Confirm the structure and the places where you plan to operate. List any trade names offline.
                2. Open the state and local agency instructions. Check who can submit, the current form, fees, delivery method and any required supporting records.
                3. Prepare a private copy sheet with the proposed name, addresses, responsible people and contact details. Use the agency's current instructions to decide which fields apply.
                4. Resolve open choices with a qualified professional. The authorized person reviews, signs and submits directly if a filing is needed.
                5. Keep confirmation numbers, acceptance notices and follow-up dates separately. Check tax registration and local permits. [IRS EIN information](https://www.irs.gov/businesses/small-businesses-self-employed/get-an-employer-identification-number)
                """,
            "patent" => """
                1. In a private workspace, index dated notes, contributors and what each person contributed. Keep technical descriptions, drawings and earlier versions there.
                2. List known publications, demonstrations, offers or sales and any agreements. Flag timing questions for a registered patent practitioner promptly.
                3. Keep a log of public references and search dates. Avoid disclosing confidential details in search terms. [USPTO search resources](https://www.uspto.gov/patents/search)
                4. Ask a practitioner to review applicant identity, inventorship, ownership, filing options, claims and timing. [USPTO resources for individual applicants](https://www.uspto.gov/patents/basics/using-legal-services/pro-se-assistance-program)
                5. The authorized filer handles submission. Save the receipt, application reference and official correspondence outside chat. [USPTO Patent Center](https://www.uspto.gov/patents/apply/patent-center)
                """,
            "trademark" or "copyright" or "license" => """
                1. Keep the exact asset or mark, version, source and dated examples in a private inventory.
                2. Index the creators, acquisition records, grants and restrictions as recorded. Preserve original copies.
                3. List questions about ownership, registration or permission for a professional. Record any resulting filings and receipts separately.
                """,
            _ => """
                1. Locate the original record and compare the version, issuer, affected people and date against the source.
                2. Identify the person responsible for follow-up and confirm timing with the issuer or a professional.
                3. Add any confirmed dates to your calendar and keep evidence of completion separately.
                """
        }) + "\n\nUS reference links checked December 12, 2026. Verify current instructions directly before relying on them.";

    private static string Summary(CaseFile c)
    {
        var missing = c.Evidence().Except(c.Have).ToArray();
        return $"### {c.Label}\nDraft for owner review. No filing or verification of standing.\n\n" +
            Instructions(c) + "\n\nOwner reports having · " + (c.Have.Count == 0 ? "none marked" : string.Join(", ", c.Have)) +
            "\nStill to check · " + (missing.Length == 0 ? "all categories marked, confirm against the originals" : string.Join(", ", missing)) +
            "\nThese are preparation topics. Applicability and completeness remain open." +
            (c.Review is null ? "" : "\n\nSpecialist follow-up\n" + SpecialistReview.Render(c.Review)) + OwnerHandoff.Render(c);
    }

    public static string Status(CaseFile c) => Summary(c) + CaseReminder.Status(c) + "\n\n" +
        (c.Evidence().Except(c.Have).FirstOrDefault() is { } next ? $"Use `have {next}` if available. " : "") +
        "Use `packet` to preview sharing and document options.";
}
