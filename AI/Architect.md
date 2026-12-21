# Project: CARDEX — Corporate Card Issuance Register

> **Keep in sync:** `CLAUDE.md` (repo root) is a condensed copy of this file and `AI/Skills/*.md`. If you change architecture, conventions or workflow here, make the same edit in `CLAUDE.md` — and vice versa.

## Context

CARDEX is the register of corporate payment cards issued to employees of hockey clubs and the web workflow to request them. Today requests travel by e-mail and spreadsheets; there is no central tracking or audit trail.

Clean Architecture, Blazor and a dark-ink/violet design system. **The UI is English-only.**


## Documentation

Behaviour is documented for the business and the users in `docs/` (`docs/business/` = source of truth, `docs/help/<audience>.md` = one role-specific guide each, the source of the planned in-app Help). Keeping it current is mandatory: skill `AI/Skills/documentation-upkeep.md`, enforced by `DocumentationTests`. This file stays the technical/functional specification for the team.

## Roles

| Role | Code | Who | Sees |
|------|------|-----|------|
| Requester | `Requester` | Any allowed employee of a club (up to ~1000 users, realistically far fewer) | Own requests and cards only |
| Processor | `Processor` | Card Office, 1–2 people | All requests and cards; completes records |
| Administrator | `Administrator` | App admin | Everything |

**Approver** (the former "supervisor"; code keeps the `Supervisor*` names and `PendingSupervisor`) and **e-commerce approver** are *not* roles: approval rights derive from being named (by e-mail) on a request at the step it currently waits for. The requester names the approver freely — the directory supervisor is only prefilled, never locked (in some companies the structure is unknown; the requester answers for the choice). `CardRequest.NoApproverNeeded` ("No approver is needed — e.g. a board member", declared by the requester, checked by Card Office) clears the approver fields and skips the approver step (`RequestWorkflow.StatusAfterSubmit`). **Assistant** (`AppUser.IsAssistant`, assigned in *Users & roles*, carried in `CurrentUserContext.IsAssistant`) is a function: the person may file requests (new, change, block, re-issue) for any card holder from an allowed domain (`RequestAccessService.CanRequestFor`; others only for their own e-mail). A request is the user's **own** when it names their e-mail as the card holder, or they filed it while they have the assistant function (`RequestAccessService.IsOwner`) — so the holder sees what an assistant filed for them; returns/rejections mail both. Anybody with the base role `Requester` can therefore see a “To approve” list. Everybody who signs in by e-mail code from an allowed domain gets a `Requester` account automatically at the first sign-in (`SignInService`; elevated roles are never derived); other people are added manually. Creating accounts from the company directory (`UserProvisioningService`) is built but **not connected yet** (phase 3 of the sign-in plan). An administrator can additionally assign the **e-commerce approver** function (`AppUser.IsECommerceApprover`), used as the proposed e-commerce approver when the directory names none.

Permission matrix: `PERMISSIONS.md`.

## Request statuses

`New request` → `Awaiting approver` (skipped with *No approver is needed*) → (`Awaiting head approval`, only for e-commerce) → `Approved` (= waiting for Card Office; **nothing goes to the bank automatically**) → `Sent to bank` (the processor checked it and clicked *Send to bank*, or *Mark as sent by hand* after a failed mail) → (`Waiting for signature`, set by hand when the bank's paper documents arrive) → `Completed`; side exits `Returned for completion` (approver sent it back) and `Rejected`.

- `New request` = saved by the requester but not yet submitted. “Save” keeps it here, “Submit for approval” moves it on.
- **Completed** = card issued **and handed over**; set manually by the processor on the admin screen (card last 4 digits + handover date required). Completed rows are **green** in the processor grid; open requests are **orange**.
- The requester may edit until Card Office sends the request to the bank (`IsEditableByRequester`: not `SentToBank`/`AwaitingSignature`/`Completed`/`Rejected`). **Any edit of an already submitted request restarts the approval chain** (back to `Awaiting approver`, or as at submission without an approver).
- Reject and return require a note.
- “Head” approver = the e-commerce approver. It is the same person for all companies except one company that has a different one (comes from the user directory; never chosen freely).
- Request types: `New`, `Change` (of an issued card: block, password reset, changed data/limits) and `NewAfterBlock` (new card for a blocked one). All three go through the same approval chain. A request that produces a card becomes a **card** once `Completed`; a `Change` is a request about a card, not a card.
- A **card** can be *blocked* (set when a block change is completed). A blocked card cannot be changed; it can get exactly one `NewAfterBlock` request.

Full lifecycle and rules: `AI/Skills/domain-and-workflow.md`.

## Screens

### Requester
- **My cards & requests** — large tiles (never an empty-looking screen; empty state has a prominent call to action). Click an open request → edit; click a completed one → read-only detail.
- **Progress of a request** — on the detail page and at the top of the edit form a row of bubbles shows the phases (Submitted · Approver (not without an approver) · E-commerce approval when relevant · Card Office check · Bank · Card issued), the current one highlighted, plus one sentence on what happens next; tiles carry the same sentence. See `AI/Skills/domain-and-workflow.md`.
- **New request / Edit request** (form):
  - **A) Company** — company + main account + up to 4 assigned accounts, from club registry (card accounts only; rule for when all accounts are offered will be delivered later).
  - **B) Card holder** — for an assistant first *The card is for* (Someone else / Myself; someone else = empty holder and approver); name, e-mail, mobile, job position; **approver** name/e-mail/phone **prefilled from the user directory but editable**, or the tick *No approver is needed*.
  - **C) Card** — card type (default limits prefilled), weekly limits cash / non-cash / total (total ≤ cash + non-cash and ≤ card-type max: embossed 200 000, Gold 500 000), e-commerce yes/no (+ approver, prefilled from the directory).
  - **D) Attachments** — ID scan (both sides) or passport + residence-address document; upload.
- **To approve & history** — requests where the user is the named approver / e-commerce approver: approve, return, reject; below it the history of the user's own decisions (derived from the audit log, never removed). The entry stays in the menu once the person has had something to decide.
- **Change / block** — started from a card tile (button “Change / block”) or a card row. The form is the new-request form prefilled with the card's current values (company and card type are fixed). On top: *Block the card*, *Prepare a request for a new card after the block*, *Reset the internet banking password*, a live *original vs requested* table, and for changed limits *Permanent* or *Temporary (from – to)*. When completed by the processor the card register is updated (data always, limits only when permanent, block date); temporary limits and password resets are recorded in the card history.
- **New card after block** — button on a blocked card tile, or prepared automatically when a block was requested with “prepare a new card”; copies the blocked card, goes through approval. Note shown: within 10 days after the block no new documents are required.

### Processor / administrator
- **Users & roles (administrators)** — list of users with role and status; add a user, change name / e-mail / role / functions (e-commerce approver, assistant), deactivate. This is how the people who process requests (Card Office, one or more) are designated: give the user the *Processor* role. Several processors are possible; they all see the same register.
- **All cards & requests** — one grid in graded lanes: *To process* (approved — the processor's turn; strongest orange, sorted first), *In approval* (pale orange), *Issued* (green), *Blocked* (red), *Closed* (grey); lane chips with counts filter in one click; filter by text/status/type; **Export** exports exactly what the grid shows after filtering (Excel .xlsx; this is the report for now).
- **Request detail with processing panel (“Admin screen”)** — *Send to bank* (Approved → Sent to bank, claimed atomically by `TryChangeStatusAsync` before the mail so it is sent once; *Mark as sent by hand* records a send outside the app), *Documents arrived — waiting for signature* (Sent to bank → Waiting for signature), a notice for requests without an approver, card last 4, valid to, handover date, salary-deduction agreement signed, signed by holder, note, documents (both sides can add documents), “Save & mark completed”.

## Workflow

```
Web form (new request / change / new card after block)   ← company/account codebooks from club registry
   ▼
Requester/assistant ─► Approver (unless "no approver needed") ─► E-commerce approver (only if e-commerce = yes)
                                   │ approval evidence stored in app data
                                   ▼
   Card Office checks the approved request (and a "no approver" declaration)  [implemented: To process lane]
   Card Office clicks "Send to bank" → app e-mails request + attachments      [implemented via IMailSender; never automatic;
     to Arena Bank (cc Card Office)                                              "Mark as sent by hand" = sent outside]
   Bank sends paper documents for signing → "Waiting for signature"       [implemented: set by hand]
   Card Office receives "Framework agreement annex"                           [not implemented]
   Requester receives "Access instructions" and "Card document"                 [not implemented]
   Card Office stores documents of the request in the app                     [implemented: documents on request]
   ▼
Application data ──► Report (export of the grid)
```

## Application data

One aggregate, `CardRequest` (plus status): number, created date, company, account(s) + currency, holder, approver (or `NoApproverNeeded`), card type, limits, e-commerce + approver, status, plus processing data (card last 4, validity, handover, agreement flags, note). Documents are separate records (`RequestDocument`, files on disk). History = `AuditEntry` per request. Never store or log a full card number.

## Integrations

| Integration | Purpose | Interface (Application) | Status |
|-------------|---------|-------------------------|--------|
| club registry | Company + bank account codebooks | `IClubRegistryClient` | **faked** (`FakeClubRegistryClient`); real rules/API later |
| User directory (HR directory) | Who may enter, holder prefill, supervisor + e-commerce approver | `IUserDirectoryClient` | **faked** (`FakeUserDirectoryClient`); endpoint not seen yet |
| Mail | Approver notifications, mail to Arena Bank (cc Card Office) with attachments, documents to requester | `IMailSender` | **faked** (`InMemoryMailSender`, logs + outbox). A real SMTP sender is out of scope for this demo. |

Every integration follows the same pattern: interface in `Application/Interfaces/Integrations`, real implementation + fake chosen by `<Name>:Provider` in `Infrastructure/DependencyInjection.cs`. Keep the fakes for local dev/test.

## Storage

Attachments are files in a restricted internal folder (`Storage:RootPath`); metadata in the repository. Contains ID/passport scans → GDPR: access only through `RequestAccessService`, retention rules still to be defined **(?)**.

## Card type codebook

Lives in code (`CardTypeCatalog`) — a change is a code change (and a seed change). Defaults per type + max total limit.

## Authentication

**Sign-in by e-mail code**. The person is identified by a normalised e-mail address.

- `Cardex.Web` — `Auth:Mode` = `EmailCode` (default; cookie `Cardex.Auth`, sliding `Auth:SessionHours`, a fallback authorization policy requires a signed-in person except `[AllowAnonymous]` pages) or `Dev` (no sign-in, the `DevUsers`/`ActiveDevUser` switcher; refused outside Development). The static page `/signin` asks the API for a code and, after the API verified it, issues the cookie; `/signout` ends it. The cookie holds only the user id, name and e-mail — roles come from the API on every call.
- Web → API: the web sends the signed-in user's id (`X-Cardex-User-Id`) and the shared key (`Api:SharedKey` → `X-Cardex-Api-Key`). `ApiKeyMiddleware` rejects `/api` calls without the key (401); outside Development the API **refuses to start** without `Api:SharedKey` and `SignIn:CodePepper`. `WebUserContextMiddleware` turns the header into the user context (inactive/unknown users get none). The API must be reachable only from the web host.
- API — `POST api/auth/code` and `api/auth/verify` (`ISignInService`): 6-digit random code, HMAC-SHA256 with `SignIn:CodePepper` stored (never the code), 10 minutes, one use, 5 attempts, throttled per address and per client IP (`SignInCode` rows; refused addresses are recorded without a code so every address behaves alike), identical answers whether or not the address is allowed, nothing logged, audit entries. A verified address finds its account by e-mail or creates a **Requester** (an address in `SignIn:BootstrapAdminEmails` is created as **Administrator**).
- Who may sign in (`SignInPolicy`): an active user with that address, a bootstrap address, or an active domain in `AllowedDomain` (*Administration → Allowed domains*, `AllowedDomainService`, administrators only). A deactivated user never signs in. `CardRequestService` refuses a request whose supervisor / e-commerce approver address cannot sign in (`SignInPolicy.CanSignInAsync`).
- Mail: `IMailSender` — `Mail:Provider` = `InMemory` (the only provider — nothing is ever sent; `Mail:LogBodies=true` shows the code in the API log). Approval mails link to `MailRouting:AppBaseUrl`/requests/{id}.
- `Auth:ForwardClientIp` / `Proxy:KnownProxies` (web): send the client address for throttling only when the web app really sees client addresses.

- **Sign-in with Microsoft** (phase 2; `Auth:Microsoft:{Enabled,TenantId,ClientId,ClientSecret}`, off by default, startup fails when enabled with a value missing): OpenID Connect (`Microsoft.AspNetCore.Authentication.OpenIdConnect`, authorization code + PKCE, scopes openid/profile/email, one tenant). The page link `/signin/microsoft` challenges; the callback is `/signin-microsoft`. In `OnTokenValidated` (`MicrosoftSignIn`) the tenant id (`tid`) must equal the configured tenant **GUID**, guests are refused (`MicrosoftIdentity.IsGuest`), and `oid` and an `email` claim are required (no UPN fall-back); the web then calls `POST api/auth/microsoft` (`SignInService.SignInVerifiedAsync`). The API opens this door only with `SignIn:MicrosoftEnabled` (default off) and `SignIn:MicrosoftTenantId`; a person is recognised by the immutable object id (`AppUser.MicrosoftObjectId`, bound at the first sign-in), the e-mail only finds the account the first time (same `SignInPolicy`; an account bound to another identity is refused; a bootstrap administrator is never created by Microsoft) The Microsoft identity is replaced by the CARDEX cookie — no token is kept. Any failure goes to `/signin?error=microsoft&method=code`. Cookie `Cardex.SignInMethod=microsoft` makes the sign-in page redirect by itself next time, except after `/signout` (`signedout=1`) or with `method=code`.
- Phase 3 (directory import of the large companies' employees and supervisors) is **later** — it waits for a data source (see the plan). The Windows-identity idea of the early design is dropped.

## Hosting & persistence

Entity Framework Core (SQL Server) with migrations — no stored procedures, no hand-written SQL (guide in `database/README.md`). One set of repositories for both providers: `Sql` (Development default; the API creates and migrates the database on start with `Database:AutoMigrate=true`) and `InMemory` (EF in-memory store, no database, data lost on restart).

## Versioning & build

The application version is set by the Azure DevOps pipeline (`azure-pipelines.yml`), not in code. `versionPrefix` (`0.0` until the application is declared production, then `1.0`) plus a pipeline `counter` (seed 1; restarts when the prefix changes) gives the build number, e.g. `0.0.7`. The pipeline sets it as the build number, builds with `-p:Version=<build number>` and, on a successful build of `main` only, tags the commit with it (`git tag` + push) — the tag shows in *Repos → Commits* and releases start from it. Local builds use the default `0.0.0-local` from `Directory.Build.props`. At runtime `Cardex.Web/Services/AppVersion` reads the assembly informational version (without the `+commit` suffix); it is shown in the sidebar footer menu (`Components/Shared/AppInfoMenu`: button *System info* that opens a small menu upwards with version and environment — room for more system info later).

## Development workflow (AI-assisted)

A feature can be built by four roles, each responsible only for its own stage — **planner** (plan only), **reviewer** (verdict on the plan and on the code, never edits), **developer** (production code and documentation, no new tests), **tester** (tests under `tests/` only, PASS/FAIL/BLOCKED with evidence) — moved by an orchestrator that exchanges everything through `.claude/workflow/current/` and never commits, pushes or deploys. At most 3 plan-review rounds and 3 repair cycles, then the user decides. Description and rules: `AI/Skills/develop-feature-workflow.md`; the roles follow `AI/Skills/plan-feature.md`, `implement-feature.md`, `write-test.md`, `review-code.md`. In Claude Code: `/develop-feature <task>`.

## Open questions

1. Real source/endpoint of the HR directory and how a user is matched to it (login name vs e-mail).
2. club registry: API, auth, test environment; rule “card accounts only, sometimes all”.
3. E-mail: SMTP vs Graph, real addresses (Arena Bank, Card Office; per company?), templates for “Access instructions”, “Card document”, “Framework agreement annex”.
4. Attachment storage location, retention (GDPR), max size (currently 20 MB).
6. Change request: what exactly “reset password for IB” triggers (today it is only recorded and mailed to the bank), whether temporary limits must be reverted automatically when they expire, whether a block should skip the supervisor approval (urgent case).
7. **Approver choice — decided (meeting with the users, 2026-11-25):** the approver is free (anybody the requester names; the directory supervisor is only proposed), the requester answers for it. Still open: how to recognise automatically people who need **no approver** (today the requester declares it and Card Office checks it).
8. Does editing by the processor on behalf of the requester need to be audited differently?
9. **Documents:** a document kind (salary-deduction agreement, amendment) and documents visible only to Card Office — later. Bank paperwork stays on paper; *Waiting for signature* is set by hand.

## Roadmap

- [x] Solution skeleton (Domain/Application/Infrastructure/Api/Web, tests, OpenAPI contract) — InMemory persistence, fake integrations
- [x] Layout shell + design system (dark ink + violet palette)
- [x] Requester: tiles + new request + edit + detail, approvals (supervisor / e-commerce), documents
- [x] Free approver choice, "No approver is needed", assistant function (requests for other holders; the holder sees them by e-mail), Card Office check before the bank (*Send to bank*, status *Sent to bank*), processor status *Waiting for signature*
- [x] Processor: grid (green/orange, filters, export) + processing panel + complete
- [x] Audit history per request
- [x] SQL persistence (EF Core repositories and migrations, `Persistence:Provider=Sql`; replaced Dapper + stored procedures)
- [x] Change request + new card after block (block, password reset, data/limit changes, permanent or temporary limits, re-issue)
- [ ] Real integrations: HR directory, club registry, SMTP
- [ ] Mail templates / document generation (“Access instructions”, “Card document”, “Framework agreement annex”)
- [x] Administrator screen: users and roles (add, change role, deactivate)
- [x] Sign-in by e-mail code, allowed domains, trusted web-to-API identity (see Authentication)
- [x] Microsoft (Entra ID) sign-in for organisation staff — built, switched off until IT registers the application
- [ ] Directory import of the large companies (waits for a data source)
- [ ] Reports beyond grid export
- [ ] In-app **Help** section rendered from `docs/help/<audience>.md` per role (documentation is ready; see `docs/README.md`)
- [ ] **Interactive guide with screenshots** — brief and screenshot list in `docs/interactive-guide/PLAN.md`; ask the owner for the screenshots before building
