namespace CSweet.Agent.ChiefBusinessAffairsOfficer;

// A workspace reference identifies a checklist inside this private owner/chat book.
// It grants no access to company records or originals.
internal static class WorkspacePreparation
{
    public static bool TrySelect(CaseBook book, string value, out CaseFile selected)
    {
        selected = null!;
        var words = value.Split(' ');
        if (words.Length is not (3 or 5 or 7) || !CaseFile.Topics.Contains(words[0]) ||
            words[1] != "for" || !Guid.TryParseExact(words[2], "N", out var id) || id == Guid.Empty) return false;
        var current = book.Cases.SingleOrDefault(x => x.WorkspaceId == id);
        if (current == null && book.Cases.Count >= 50 ||
            current != null && current.Topic != words[0]) return false;
        var seed = new CaseFile { Number = current?.Number ?? book.Next, Topic = words[0], WorkspaceId = id };
        HashSet<string> keys = [];
        for (int i = 3; i < words.Length; i += 2)
        {
            if (words[i] is not ("state" or "structure" or "applicant" or "disclosed") ||
                !keys.Add(words[i]) || !seed.Edit(words[i], words[i + 1])) return false;
        }
        if (current != null && current.State == seed.State && current.Structure == seed.Structure &&
            current.Applicant == seed.Applicant && current.Disclosed == seed.Disclosed)
            selected = current;
        else
        {
            if (current != null)
            {
                // A reported checklist can be reopened, but never replaced with new facts.
                if (current.Outcome != null) return false;
                book.Cases.Remove(current);
                seed.Revision = current.Revision + 1;
            }
            else book.Next++;
            selected = seed;
            book.Cases.Add(seed);
        }
        book.Active = selected.Number;
        return true;
    }
}
