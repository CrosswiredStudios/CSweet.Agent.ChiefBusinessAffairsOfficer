# Business Affairs team

The Chief Business Affairs Officer (CBAO) is the owner's contact. A small model should be able to understand a single question without seeing the whole company, earlier chats or a list of tools. Use separate workflows for separate decisions. Five independently installed specialists can serve the manager through public capability bindings. Only Public Research requests brokered web access. The others have no platform grants. Local checklists and drafts work without the specialists.

## Responsibility map

| Role | Input | Output | Boundary |
| --- | --- | --- | --- |
| Chief Business Affairs Officer | Current authenticated owner request and authorized case status | Next question, choice of workflow, review packet and unresolved items | Keeps decisions with the owner. Cannot satisfy a request for professional representation |
| Formation Coordinator | Owner-selected jurisdiction and structure, availability of records | Neutral comparison, agency links, missing records and filing checklist | No choice of structure, tax election, jurisdiction or form for the owner |
| IP Records Specialist | Asset category, record availability, applicant category and disclosure flags | Evidence index, open questions and a practitioner handoff checklist | No unpublished description in a model prompt, no conclusions about ownership, inventorship, infringement or patentability |
| Records Coordinator | Owner-confirmed record type and source category | Follow-up checks for permits, renewals, notices and agreements | No guessed dates, automatic renewals or certification of standing |
| Public Research Specialist | Explicitly approved agency page code | Matched heading, phrase, UTC retrieval time and digest | No free-form search, private case or invention details |
| Filing Coordinator | Selected procedure and page code, packet and page hashes | Preparation steps for the owner or practitioner | Cannot sign, submit, pay or check agency status |

Keep the CFO and tax preparer as peers. They receive only approved financial questions. Route legal interpretation to a licensed professional and patent representation to a qualified patent practitioner. Our pilot does not send material to professionals. The owner decides whether to create or share documents.

## Small-model design

* Provide one narrow task at a time. The manager can present named workflows directly. An optional model can select one published guide. A topic suggestion cannot open, update, export or submit a case.
* Keep fixed checklists, source selection by jurisdiction, missing fields, dates, permissions, keys, output wording for sensitive boundaries and review status in code. Unknown is a valid answer. Missing evidence stays visible.
* An independent specialist gets only the relevant typed facts. Never forward an entire conversation. Use an authorized same-business capability binding or a tracked coordination session. Check the current recipient and grants at dispatch and again at result acceptance.
* For a future model judgment, use a named choice from a small set with an explicit uncertain result. Validate before applying, allow one correction and then offer explicit choices. A malformed result or extra field grants nothing. Never let a model compose a filing or select the owner's answer.

## Installed providers

| Repository | Capability | Review scope |
| --- | --- | --- |
| `CSweet.Agent.BusinessAffairs.FormationCoordinator` | `business-affairs.formation-checklist.v1` | State, structure and record availability |
| `CSweet.Agent.BusinessAffairs.IPRecordsSpecialist` | `business-affairs.ip-inventory.v1` | Asset type, evidence flags and optional patent applicant and disclosure categories |
| `CSweet.Agent.BusinessAffairs.RecordsCoordinator` | `business-affairs.record-checklist.v1` | Record type, source category and evidence flags. No actual dates |
| `CSweet.Agent.BusinessAffairs.PublicResearchSpecialist` | `business-affairs.official-source.v1` | Single source code. Receives no case fields |
| `CSweet.Agent.BusinessAffairs.FilingCoordinator` | `business-affairs.filing-guide.v1` | Source code, procedure and two hashes |

After a private CEO requests a review with the current packet code, `SpecialistReview.AskAsync` sends `idempotencyKey`, `topic` and `facts` to the approved same-business provider. The key hashes the scope, packet revision and owner turn. A response contains only `checks`, one to three distinct codes. The manager rejects unexpected topics, extra fields and unknown checks and renders approved text locally. The platform resolves the current binding. The owner approves sharing with the bound provider for that function, without selecting a specific employee.

The specialist has no access to the owner's working files. The manager checks the sender again after a review and uses the operating-state revision to reject a concurrent change. A corrected case requires a fresh preview. These checks are synchronous and do not create work items, calendar entries or staff appointments.

## Preparing a handoff

`OwnerHandoff.Preview` shows the agency link and what each provider receives. The manager maps CA, DE and WY LLCs and corporations to their state sites. Other formation cases use SBA material and require independent local checks. Permits and annual reports also use general SBA material. A page match never verifies local requirements. The US patent, mark and copyright checks use their respective agency sites. Agreements, governance records, privacy inventories and licenses remain record-only.

`OwnerHandoff.TryApplyAsync` accepts the approved research codes, fixed text, page digest and a retrieval time within ten minutes with one minute of forward clock tolerance. A filing guide requires a checklist review and a page check no older than 24 hours. The manager compares both hashes, the allowed path and required verification and receipt steps. It renders all owner-facing prose locally. A new explicit request uses a new read key so a cached provider failure can recover. Replaying the same delivery retains the original key.

`sent`, `accepted` and `returned` are private owner statements about actions taken separately. Once a submission is reported the original case is locked against factual revisions. Start a new checklist to prepare corrections. Keep signed documents, receipts, submission IDs and payment records outside the conversation.

## Calendar

`CaseReminder.HandleAsync` uses only Calendar read, create and cancel. It subtracts a chosen number of local calendar days from a date supplied by the owner and previews a shared event at 09:00 in the business time zone. A confirmed event names the requesting human as attendee, omits the subject and uses a zero-minute native alert. It has no work assignment. Calendar owns dispatch and recovery.

The manager saves a pending request before creating the event and retries the same creation key on a lost reply. It rereads the event and checks the original revision before cancellation. A changed or missing event requires owner reconciliation in Calendar. Detaching removes only the case link. An active or pending link blocks changing the date or forgetting the case.

The manager owns the case reference, revision and authorization. Recompute deterministic checks before accepting results. Keep the contract independent of names, agent IDs, repositories and model providers.

For work spanning callbacks, persist a revision-bound request and a stable operation key. Reconcile the current session after a wake or restart. Discard late results for a changed case and show the outstanding work. Check the accepted effect by key before retrying. Never conclude a third party received a filing from an attempted transmission. A lost receipt requires reconciliation.

## Before external use

Review the product scope, descriptions and each supported jurisdiction with qualified counsel. Verify agency sources, their effective dates and review intervals. Suppress expired facts. Keep official links available for unsupported jurisdictions. Review data retention and access before collecting additional information. Require explicit, revision-specific owner approval for each transfer of information. Keep the filing and payment paths disabled until separately reviewed and implemented.

The Command Center uses Business Affairs. Further hiring integration should use the same wording. Keep existing stored widget keys and reporting contracts compatible. Match the administrative work separately from professional coverage. Publishing a status requires evidence and an authorized reporter. A prepared packet has no effect on a business's standing.
