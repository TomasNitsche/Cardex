# Skill: CARDEX Domain & Workflow

Business concepts and the request lifecycle. Code: `Cardex.Domain`, `Cardex.Application` (`RequestWorkflow`, `CardRequestService`, `RequestAccessService`).

## Concepts

- **CardRequest** — one aggregate for a request and, once completed, the register entry of the card. Type `New`, `Change` or `NewAfterBlock` (only `New` implemented). Holder, company, accounts (main + up to 4 assigned, each number + currency), card type, weekly limits (cash / non-cash / total), e-commerce flag + approver, status, processing data (card last 4, valid to, handover date, agreement flags, note), decision note.
- **RequestDocument** — metadata of an attached file (bytes in `IFileStorage`). Both requester and processor can add documents.
- **AuditEntry** — who / when / what / which request. Shown as “History”.
- **Codebooks** — Company and BankAccount (club registry, faked), CardType (`CardTypeCatalog` in code: default limits + max total; embossed 200 000, Gold 500 000).

## Limit rules (`CardRequestValidator`)

`total <= cash + non-cash` and `total <= CardType.MaxTotalLimit`; mandatory fields; valid e-mails; max 4 assigned accounts; e-commerce ⇒ approver e-mail required.

## Status model (`RequestWorkflow`)

```
New ──submit──► PendingSupervisor ──approve──► Approved ──processor: Send to bank──► SentToBank ──processor completes──► Completed
                  │   ▲                         ▲      (or Mark as sent by hand)        └─(documents arrived)─► AwaitingSignature ──completes──► Completed
                  │   │ (e-commerce only)       │
                  │   └─► PendingHeadApproval ──┘ approve
                  ├─ return ─► ReturnedForCompletion ──submit──► PendingSupervisor
                  └─ reject ─► Rejected (final)
   (NoApproverNeeded: submit skips PendingSupervisor — to PendingHeadApproval or Approved; never to the bank)
```

- Display labels: New request · Returned for completion · Awaiting approver · Awaiting head approval · Approved · Sent to bank · Waiting for signature · Rejected · Completed. ("Approver" is the former "supervisor"; the code keeps `PendingSupervisor` / `Supervisor*`.)
- **Submit** goes to `RequestWorkflow.StatusAfterSubmit`: `PendingSupervisor`, or with `NoApproverNeeded` straight to `PendingHeadApproval` (e-commerce) or `Approved` — never to the bank. The approver fields are cleared then.
- **Approved = waiting for Card Office.** Nothing is mailed to the bank on approval. The processor checks the request and sends it: `ProcessingInput.SendToBank` → bank mail → `SentToBank` (audited "Sent to bank"); the request is claimed first (`ICardRequestRepository.TryChangeStatusAsync`, Approved → SentToBank atomically, so it is mailed once) and given back on a failed mail ("Sending to bank failed"); `ProcessingInput.MarkSentByHand` (always offered on Approved) records a send outside the app. Requests approved before this rule (when approval mailed the bank) are recorded with it, so they are not mailed twice.
- **Waiting for signature** (`AwaitingSignature`): set by the processor by hand on a `SentToBank` request (`ProcessingInput.MarkAwaitingSignature`, audited "Waiting for signature") when the bank's paper documents arrive. Lane *To process* = `Approved`/`SentToBank`/`AwaitingSignature` (`IsWithProcessor`); completion only from `SentToBank`/`AwaitingSignature` (`CanBeCompleted`).
- **Editable by requester** until sent to the bank (not `SentToBank`/`AwaitingSignature`/`Completed`/`Rejected`). **An edit of a submitted request restarts the approval** (`StatusAfterEdit` = `StatusAfterSubmit`); `New`/`Returned` stay as they are until submitted.
- Reject/return need a note; the note is shown to the requester.
- **Completed** requires card last 4 digits (exactly 4) + handover date; only from `SentToBank` / `AwaitingSignature`. Done manually by the processor.
- **Grid colors:** `Completed` → green; every open status → orange; `Rejected` → grey.
- Derived display values are computed, not stored redundantly.

## Who may do what

`PERMISSIONS.md`; enforced in `RequestAccessService`. Foreign requests read as “not found”. *Own* = naming the user's e-mail as the card holder, or filed by the user while they are an assistant (`IsOwner`); filing for somebody else needs the assistant function (`CanRequestFor`), and the holder must be from an allowed domain.

## E-mail steps (`IMailSender`)

1. On submit/restart: notify the approver (without an approver: the head approver, or nobody — the request waits for Card Office); after the approver's approval of an e-commerce request: notify the head approver.
2. When the processor clicks *Send to bank* (never on approval): mail the request + attachments to Arena Bank (`MailRouting:BankAddress`), cc Card Office (`MailRouting:ProcessorAddress`); audited as “Sent to bank”.
3. On reject/return: mail the card holder and, when somebody else filed the request (assistant), the filer too, with the note.
4. Not implemented yet: “Framework agreement annex” to Card Office, “Access instructions” and “Card document” to the requester.

## Change requests and re-issue (`Type = Change` / `NewAfterBlock`)

- **Target:** `TargetRequestId` points to an issued card (`CardRequest.IsIssuedCard` = completed `New`/`NewAfterBlock`). The requester may only target their own cards (processors any). A change takes **company and card type from the card** (not editable).
- **A Change holds the REQUESTED state** in the normal request fields; the *original* is the card. `RequestChanges.Diff(original, requested)` lists what differs (shown in the form and in the detail; after completion the exact values live in the card's history, because the card itself has been updated).
- **Change-only fields:** `BlockCard`, `ResetBankingPassword`, `IssueNewAfterBlock` (only with a block), `LimitChange` (`Permanent`/`Temporary`), `TemporaryFrom/To`.
- **Rules (`RequestChanges.Validate`, `CardRequestService.BindTargetAsync`):** something must change (a value, a block or a password reset); limits that differ need a kind; temporary needs from ≤ to and to ≥ today; one open change per card; no change on a blocked card; a re-issue needs a blocked card and only one non-rejected re-issue per card; nobody is their own supervisor / e-commerce approver.
- **Approval chain:** identical to a new card (approver, unless NoApproverNeeded → e-commerce approver if e-commerce → bank mail).
- **Completing a Change** (`ProcessChangeAsync`, no card number/handover needed): the card gets the standing data of the change; limits only when `Permanent`; `BlockCard` ⇒ `IsBlocked` + `BlockedAt`; password reset and temporary limits are only audited on the card. With `BlockCard` + `IssueNewAfterBlock` a `NewAfterBlock` request (status `New`, copy of the blocked card) is prepared for the original requester and they are notified.
- **Grid/tile colors:** blocked card → red tint; issued card → green; open request (any type) → orange; completed Change / rejected → grey.
- A completed `NewAfterBlock` becomes a card like a `New` one (processor enters the new card's last 4 digits and handover date).

## Progress of a request ("the road", `RequestProgress`)

The requester must always see where the request is and what happens next. `RequestProgress.Build(request, auditHistory)` returns the phases (shown as bubbles on the detail page, the edit form and as one sentence on the tile); `RequestProgress.NextText(request)` the plain sentence. Nothing is stored — it is derived from the status and the audit history.

- Phases: **Submitted → Approver (omitted with NoApproverNeeded) → E-commerce approval (only when e-commerce is requested) → Card Office check → Bank → Card issued** (a change ends with *Change done*).
- States of a phase: done (with who/when from the audit log), current, upcoming, failed (rejection: at the head phase if the approver had already approved in this round, otherwise at the approver).
- An edit that restarted the approval starts a new round: earlier approvals are not shown as done.
- Who moves it on: *New/Returned* → the requester submits; *Awaiting approver / head approval* → that approver; *Approved* → **Card Office (processor)** checks it and sends it to the bank; *Sent to bank* / *Waiting for signature* → the bank, then Card Office: the card is handed over, the processor records last 4 digits + handover date and marks the request completed.
- If the audit action names in `CardRequestService` change, `RequestProgress` (constants at its top) must change with them.
