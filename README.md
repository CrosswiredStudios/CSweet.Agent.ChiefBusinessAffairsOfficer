# Chief Business Affairs Officer

An owner-facing AI self-help tool for US business setup, intellectual property records and ongoing paperwork. It provides general information and preparation checklists. It cannot give legal advice, choose a structure, establish ownership, draft claims, represent anyone, certify standing or file anything. Seek qualified professional advice for your circumstances. The optional research provider reads public government pages. This pilot has no access to private government accounts or transaction systems.

## Try it

Once installed, open a private direct conversation as the business's current human CEO. Use one message per line. Try synthetic cases first.

```text
compare
start formation
state DE
structure llc
have name
have location
packet
```

Use the actual two-letter state or DC code and your own choice of `sole`, `partnership`, `llc` or `corporation`. A change of state or structure clears the evidence flags. The guide includes links for California, Delaware and Wyoming and general SBA information for other states. No local rules, fees or deadlines are inferred.

```text
start patent
applicant company
disclosed yes
have timeline
packet
```

Use `applicant individual` or `applicant unknown` as applicable. Prior public disclosure can also be `no` or `unknown`. Keep technical details, identity data, addresses, passwords and actual documents outside chat. Direct chats can be retained in C-Sweet and its memory system. No privilege is promised.

```text
start permit
due 2027-06-10 notice
cases
open 1
status
```

Each `start` creates a new numbered checklist. Also try trademark, copyright, license, annual-report, agreement, governance or privacy. Mark one category at a time with `have` or `missing`. Only ongoing records accept a date with source category notice, agreement, calendar or registry. `clear date` removes it. The index sorts by date. The date alone creates no event.

Use `reminder` to preview a same-day Calendar alert, or `reminder 7` for a week ahead. Choose 1–30 days ahead. Copy the displayed command to schedule it at 09:00 in the business time zone. The shared business calendar shows a generic title, time and participants, including you. Use `reminder` again to check, retry or cancel. Resolve the link before changing the date or forgetting the checklist. If someone changed the event externally, check Calendar first. Detaching the link leaves the event alone.

## Review controls

`packet` shows a draft and commands specific to the current revision. Copy the command for the desired action.

- `share` asks the approved same-business provider about the displayed categories. Check the binding before sharing. A provider sees the topic and flags plus an opaque key, never dates, transcripts or original files. The assistant works without these optional hires. See the [team plan](docs/team.md).
- `research` requests a single public agency page for a supported case. The provider gets the page code and an opaque key. The result shows the link, retrieval time, matched text and digest. Verify actual requirements with the issuing office. A new check replaces any current guide.
- `guide` requests an owner handoff after both a checklist review and a public page check within 24 hours. Only the procedure, page code, packet and page hashes and an opaque key go to the coordinator. Use the worksheet privately. Keep sensitive details out of chat and company drafts.
- After submitting separately, `sent` records your own report. Later, use `accepted` or `returned` only after you check the agency response. These statements cannot verify status. Start a new case for corrections.
- `document` saves the displayed packet as a company draft with the CEO as steward. Company access rules apply. The same revision reuses the draft. Earlier documents survive edits.
- `forget` removes the current working checklist. Chat, historical revisions and existing documents remain. Working files use installation-scoped operating state by CEO and chat, with up to 50 active cases per chat.

For example, after the formation example, copy the `share` command, request `packet` again, copy the `research` command, then request `packet` again to get the `guide` command. Use the most recent preview for each action. The agent rejects codes from another case or an older revision. Correcting a selection invalidates prior checks and the current draft link.

## Model and access

Ordinary interaction uses commands and fixed guides. For a short, public question try `ask ai How can a shop document trademarks?`. This sends the question after the prefix to the configured model. Do not include sensitive information. Basic input filters cannot detect every secret. Only a guide name is accepted. The agent sends no case or history to that call and exposes no tools. A missing or invalid choice cannot change records. The C-Sweet chat service itself requires an enabled provider.

`BusinessAffairsOfficer` requires private chat membership and the human CEO directory returned by the `financeContacts` operation on the finance profile read grant. This installation must support that operation. The agent requests no transactions. Evidence flags and dates are owner statements. No reports go to the dashboard. Review the pilot with qualified counsel before external use.

## Verify locally

Run `dotnet test -c Release` and `./scripts/Test-Bundle.ps1` with .NET 10, PowerShell and Python 3. The latter builds a verified framework-dependent Linux x64 bundle and checksum under `artifacts`. The package references SDK and Testing 5.55.0. Deploy reviewed releases through Installed Agents.

Set `CSWEET_REVIEW_MODEL_URL` to an OpenAI-compatible API base including `/v1` and `CSWEET_REVIEW_MODEL` to the served model for the optional synthetic live guide test. It sends only synthetic questions and the production prompt. The other tests use scripted broker responses.

From C-Sweet run `dotnet test tests/CSweet.BusinessAffairsWorkflow.Tests -c Release -p:CSweetSourceRepositoriesRoot=D:\Repositories` with the six source repositories in that parent directory.

## In-page assistance

The `business-affairs-workspace-v1` specialization enables the Business Affairs panel. The module sends a normal private message to the selected manager. `Prepare formation for <opaque-reference> state CA structure llc` opens or refreshes a linked working checklist. Patent cases can include applicant and disclosure categories. No dates, names, documents, EINs, notes or detailed descriptions are copied. Reply buttons use the current confirmation code and the usual CEO and revision checks. Cases remain scoped to the current private conversation. Company records survive staff changes separately.

`ein prepare`, `ein alternatives` and `ein recover` link to IRS guidance without accessing stored values. Keep personal identifiers on the issuing agency's site.
