# CARDEX — Corporate Card Issuance Register

This file is auto-loaded by Claude Code at the start of every session in this repo. It condenses `AI/Architect.md` and `AI/Skills/*.md` — read those files directly for full detail.

> **Keep in sync:** other developers use other AI tools (Cursor, Copilot, ...) pointed at `AI/Architect.md` and `AI/Skills/*.md`, not at this file. Whenever architecture, conventions, or workflow change here, make the same edit in the relevant `AI/*.md` file(s) — and vice versa. Don't let the two drift apart.

## What CARDEX does

CARDEX is the evidence (register) of **issued corporate payment cards** of hockey clubs, plus the web workflow for requesting them. It replaces e-mail/spreadsheet handling.

- **Requester (card holder-to-be)** — any employee of a club. Sees only **their own** cards/requests in a simplified, large (non-empty-looking) grid. Can submit a **New request**, and **edit it until it is processed**. After processing sees the record and its detail. Can also submit a **Change request** (block card, change limits/accounts, re-issue after block).
- **Processor (Card Office, 1–2 people)** — sees **all** requests and cards in one grid: **green = issued card, orange = new/open request**. Adds data and documents (card handover date, card number, validity, signed agreements, notes), manages the register.
- **Approvers** — the **approver** the requester names (the directory supervisor is only prefilled, editable; the requester answers for the choice; *No approver is needed* skips the step, e.g. board members) and, for e-commerce, a dedicated e-commerce approver.
- **Assistant** — a function an administrator assigns: files and manages requests for other card holders (any holder from an allowed domain). A request is *own* for the card holder (matched by e-mail) and, while they keep the function, for the assistant who filed it.
- Workflow (see `AI/Skills/domain-and-workflow.md`): web form → approver (unless none needed) → (e-commerce approver) → Card Office checks it and clicks *Send to bank* (never automatic) → app e-mails attachments to Arena Bank (copy Card Office) → bank sends paper documents for signing (processor marks *Waiting for signature* by hand) → Card Office stores documents → requester receives card documents.
- Data sources: company and bank-account codebooks come from **club registry**; the list of users allowed to enter and request comes from an integration (see open questions in `AI/Architect.md`).

## Solution architecture (Clean Architecture)

```
Cardex.sln
├── src/
│   ├── Cardex.Domain/           Entities, enums, domain rules — no external dependencies
│   ├── Cardex.Application/      DTOs, interfaces (Interfaces/{Repositories,Services,Integrations}),
│   │                             services, static mappers (Mappings/) — depends on Domain only
│   ├── Cardex.Infrastructure/   Implements Application interfaces: EF Core (Persistence/: DbContext, Configurations,
│   │                             Repositories, Migrations), file storage (Storage/),
│   │                             integrations (Integrations/: club registry, bank mail, user directory)
│   │                             Wired in DependencyInjection.cs
│   ├── Cardex.Api/              Thin REST controllers, DI wiring, OpenAPI contract generation
│   └── Cardex.Web/              Blazor Web App (.NET 10, Interactive Server), calls Api via HttpClient,
│                                 references Application for DTOs
├── tests/
│   ├── Cardex.Application.Tests/    xUnit, no mocking framework — plain objects / in-memory fakes
│   ├── Cardex.Infrastructure.Tests/ services and the in-memory/EF repositories (flows, sign-in, Microsoft sign-in), SQL Server tests that skip without a server
│   ├── Cardex.Api.Tests/            the real API started in memory (WebApplicationFactory): shared key, user header, sign-in endpoints, startup guards
│   └── Cardex.Web.Tests/            small web pieces: return URL, sign-in cookie, user accessor, key handler
├── database/                     README only: how the database is created and migrated (EF Core migrations)
└── contracts/contract.yaml       Auto-generated OpenAPI spec on every Cardex.Api build — never hand-edit
```

Target framework: **.NET 10**. Namespaces follow folder structure (`Cardex.<Project>.<Folder>`).

## Rules to enforce

1. **No AutoMapper** — static mapping methods in `Application/Mappings/*Mapper.cs`.
2. **Persistence = Entity Framework Core only** (no Dapper, no raw SQL, no stored procedures). Provider switched via config (`Persistence:Provider` = `Sql` | `InMemory`) in `Cardex.Infrastructure/DependencyInjection.cs`; the repositories exist **once** and work on both (EF in-memory store for `InMemory`) — no provider-specific queries, except where the in-memory store lacks a database feature (case-insensitive collation, identity numbering): those few branches stay inside the repositories, commented.
3. Schema changes = a new EF migration in `Cardex.Infrastructure/Persistence/Migrations` (see `database/README.md`); never edit an applied migration. Migrations are applied on start with `Database:AutoMigrate=true` (Development; deployment as agreed with IT) — nobody writes SQL scripts for releases.
4. All new NuGet packages must use **free/open-source** licenses.
5. `contracts/contract.yaml` regenerates on `Cardex.Api` build — never hand-edit.
6. Every state change (request submitted/edited/approved/rejected, card issued/blocked, document uploaded, e-mail sent) must be written to the audit log (`AuditEntry`).
7. Permission checks go through `RolePermissions` / `RequestAccessService` — never ad-hoc `if (role == ...)` in controllers or Razor.
8. **Personal data is sensitive** (ID/passport scans, full card data). Never store or log full card numbers (last 4 digits only) and never log attachment contents.
9. Prefer minimal, targeted diffs; match existing formatting/brace style of the touched file.
10. Code, identifiers, comments, commit messages **and UI text: English**. (The business speaks Czech; the application does not.)
11. **Documentation goes with the feature — and is caught up if it was missed.** Any new, changed or removed behaviour that a user or the business can notice (screens, labels, statuses, rules, roles, permissions, notifications, process steps) updates `docs/business/` and the `docs/help/<audience>.md` of each affected role in the same change where possible, following the skill `AI/Skills/documentation-upkeep.md` (Claude Code: skill `cardex-documentation`). Help files are scoped to one audience each — never explain one role's powers to another. If the change makes a screenshot of the interactive guide new or outdated, the same skill creates a screenshot task in `docs/interactive-guide/tasks/` that tells the team what to deliver (never fake a screenshot) — If a change was committed without its documentation, it is **not a blocker**: the next change catches it up together with its own (skill section 6c; `scripts/Check-DocumentationDrift.ps1` shows what happened since the point recorded in `docs/documentation-sync.md`). Before a release the documentation must be fully caught up. `dotnet test --filter DocumentationTests` must pass.

## Blazor UI (Cardex.Web)

- Interactive Server render mode applied **globally** via `<Routes @rendermode="RenderModeForPage" />` in `App.razor` (code in `App.razor.cs`): every page is interactive, except a page marked `[ExcludeFromInteractiveRouting]` — only `/signin`, which is rendered statically because it sets the sign-in cookie (so its form inputs are plain HTML; Radzen inputs need a circuit). Never `@rendermode` on individual pages.
- All markup is built from **Radzen.Blazor** components (MIT): `RadzenStack`/`RadzenRow`/`RadzenColumn` for layout, `RadzenText` for headings and paragraphs (`TagName`), `RadzenButton`, `RadzenLink`, `RadzenTextBox`/`RadzenNumeric`/`RadzenDatePicker`/`RadzenDropDown`/`RadzenCheckBox`, `RadzenDataGrid`, `RadzenCard`, `RadzenAlert`, `RadzenBadge`. Do not hand-write `<div>`, `<p>`, `<h1..h6>`, `<button>`, `<input>`, `<select>`, `<table>` markup. The existing design-system CSS classes stay on the Radzen components (`class="card-title"`, `class="form-field"` ...), so the look does not change. Only the semantic landmarks (`header`/`nav`/`main`), inline `span`/`strong`/`svg`, the `InputFile` drop zone (Radzen cannot hand a Blazor Server circuit an `IBrowserFile`), the Blazor framework error bar and `ReconnectModal` stay plain HTML — and the sign-in page (`SignIn.razor`), which is rendered statically without a circuit, so its `<form>`, `<input>` and `<button>` are plain HTML styled with the Radzen classes. Radzen is themed in `wwwroot/radzen-theme.css` (maps tokens to `--rz-*`) — do not use Radzen's own palette.
- Repeating UI patterns are shared components in `Components/Shared` (`PageHeader`, `CardHeader`, `FormField`, `CheckField`, `InfoRow`, `Notice`, `EmptyState`, `DocumentItem`, `BadgePill`, `StatusBadge`, `LaneChip`, `ChangeLinesGrid`, `CardRowActions`) — use them instead of repeating the markup.
- Every component and page with code is split in two files: markup in `X.razor`, code in `X.razor.cs` (`public partial class X`, `[Inject]` properties instead of `@inject`, explicit `using`s because `_Imports.razor` does not apply to `.cs`). No `@code` blocks.
- Styling in `wwwroot/cardex.css` — the design system (tokens: primary ink `#1E1B2E`, accent violet `#7C3AED`, surface `#F6F5FA`, status colors). Do not introduce a new palette; row status colors: **green = issued**, **orange = open request**. Full spec: `AI/Skills/ui-design-system.md`.
- Two UX modes in one layout shell: **Processor** (dense grid, green = issued, orange = open, filter + export) and **Requester** (large tiles, only own records, never an empty screen — prominent “New request” action).
- Menu entries appear only when they have something for the person (*To approve & history* only with pending decisions or a decision history, *Administration* only for administrators). Roles are managed in the app (*Administration → Users & roles*); the approver is derived from requests, never assigned; the e-commerce approver (fallback when the directory names none) and the assistant are functions an administrator can assign. A Requester account is created automatically at the first sign-in by e-mail code from an allowed domain (`SignInService`); others are added by hand. Creating accounts from the company directory (`UserProvisioningService`) is built but not connected yet — it belongs to phase 3 of.

## Authentication (sign-in by e-mail code)

`Auth:Mode` of the web app: `EmailCode` (default; plus **Sign in with Microsoft** when `Auth:Microsoft:Enabled`, one tenant that must be named by its GUID, members only — guests refused, people recognised by the immutable object id (`AppUser.MicrosoftObjectId`), the e-mail claim only finds the account the first time; the API opens the door only with `SignIn:MicrosoftEnabled`, default off — built, off until IT registers the app) = the static page `/signin` asks the API (`api/auth/code`, `api/auth/verify`, `SignInService`) for a one-time code, the API verifies it and the web issues the cookie `Cardex.Auth`; `Dev` = no sign-in, the `DevUsers` switcher (Development only). Who may sign in: an active user with that e-mail, an address in `SignIn:BootstrapAdminEmails`, or an active domain of *Administration → Allowed domains* (`SignInPolicy`); the first sign-in creates a Requester. The API trusts the identity the web app sends only with the shared key (`Api:SharedKey`, `ApiKeyMiddleware`) and refuses to start outside Development without `Api:SharedKey`, `SignIn:CodePepper`. Codes go through `IMailSender` (the in-memory fake in this demo: nothing is sent, use `Mail:LogBodies=true` in Development to see a code in the API log). Never log or store a code, never put it in a subject, never make the answer depend on whether an address is allowed. Details: `AI/Architect.md` → *Authentication*, plan and status:.

## Versioning

The version comes from the Azure DevOps pipeline (`azure-pipelines.yml`): `versionPrefix` (`0.0` until production, then `1.0`) + a counter → build number (e.g. `0.0.7`), passed to the build as `-p:Version=...`, and a successful build of `main` tags the commit with it. Local builds are `0.0.0-local` (`Directory.Build.props`). The UI reads it via `Cardex.Web/Services/AppVersion` and shows it in the sidebar footer menu `AppInfoMenu` (*System info*). Never hard-code a version in code; to change the major/minor, change `versionPrefix` in the pipeline. Details: `AI/Architect.md` → *Versioning & build*.

## Claude Code project setup

- `.claude/agents/` — `cardex-code-reviewer`, `cardex-test-writer` subagents (for `/feature-done`) and `planner`, `developer`, `tester`, `reviewer` (for `/develop-feature`).
- `.claude/commands/feature-done.md` — `/feature-done` runs both in parallel after a feature is implemented.
- `.claude/skills/develop-feature/` — the autonomous multi-agent workflow, started with `/develop-feature <task>`: planner writes a plan, reviewer approves it (max 3 rounds), developer implements (code + docs, no new tests), tester writes/runs tests (files under `tests/` only), reviewer reviews the code, at most 3 repair cycles. **Each agent is responsible only for its own stage** — the planner and reviewer never write source, the tester never touches production code, the developer never plans or declares done; the orchestrator checks it with `git status` after every stage. Agents exchange state only through `.claude/workflow/current/` (git-ignored; earlier runs move to `.claude/workflow/archive/`). It never commits, pushes or deploys. Tool-agnostic description: `AI/Skills/develop-feature-workflow.md`.
- `AI/Skills/` — repo-specific skills (architecture, conventions, domain/workflow, UI design system, **documentation upkeep**, and the workflow roles: `plan-feature`, `implement-feature`, `write-test`, `review-code`).
- `.claude/skills/cardex-*/` — Claude Code entry points of those skills: `cardex-documentation`, `cardex-plan-feature`, `cardex-implement-feature`, `cardex-write-test`, `cardex-review-code` (each only says "follow `AI/Skills/<name>.md`", so other AI tools read the same rules).
- `docs/` — business documentation (`docs/business/`, source of truth) and the role-specific Help sources (`docs/help/`); see `docs/README.md`.
- `AI/Prompts/` — tool-agnostic prompt templates.
