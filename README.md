# CARDEX

Register of issued corporate payment cards and the web workflow for requesting them (.NET 10, Blazor, Clean Architecture). Portfolio-friendly demo with fictional ice hockey clubs and fake integrations.

## What it looks like

**Processor (administrator) — the register of all cards and requests.** Green rows are issued cards, orange rows are requests waiting to be processed.

![Register of all cards and requests (processor view)](docs/images/readme-processor-register.jpg)


**Requester (who is also a supervisor) — my cards and requests.** Large tiles, only the person's own records, with a prominent *New request* action.

![My cards and requests (requester view)](docs/images/readme-requester-my-cards.jpg)


> Status: new card, change/block and new-card-after-block flows (requester, approvals, processor) work on SQL Server (or in-memory) with **fake integrations** (club registry, HR directory, mail). See the roadmap in [AI/Architect.md](AI/Architect.md).

## Solution structure

```
src/
  Cardex.Domain/           Entities, enums
  Cardex.Application/      DTOs, services, static mappers, interfaces
  Cardex.Infrastructure/   EF Core (SQL Server / in-memory), migrations, storage, integrations
  Cardex.Api/              REST API                      http://localhost:5380
  Cardex.Web/              Blazor Web App (Interactive Server)   http://localhost:5399
tests/                      xUnit
database/                   how the database is created and migrated (EF Core migrations live in Infrastructure)
contracts/contract.yaml     Auto-generated OpenAPI (on API build)
AI/                         Architect.md, Skills/, Prompts/ — project knowledge for humans and AI tools
```

## Getting started (first run on your machine)

### 1. Prerequisites

- .NET 10 SDK
- SQL Server or SQL Server Express (default instance name `localhost\SQLEXPRESS`) — *or* skip the database and use the in-memory mode (see below)

### 2. The database creates itself

There is nothing to install by hand. The API creates the database `Cardex` and applies the **Entity Framework Core migrations** when it starts (`Database:AutoMigrate` is `true` in `appsettings.Development.json`); the dev users and demo requests are added by `DevSeedOnStartup`. Pulling a change that adds a migration needs nothing either — the next start applies it.

| Situation | What to do |
|-----------|------------|
| Different server / instance | change `ConnectionStrings:Cardex` (step 3) |
| Database created earlier by the old SQL scripts (it has no `__EFMigrationsHistory` table) | drop it once: `sqlcmd -S "localhost\SQLEXPRESS" -E -C -Q "DROP DATABASE Cardex"`, then start the API |
| Start from scratch | the same `DROP DATABASE`, then start the API |

Details, how to add a migration and deployment: [database/README.md](database/README.md).

### 3. Point the API at your database

The API reads the connection string from `src/Cardex.Api/appsettings.Development.json`:

```json
"Persistence": { "Provider": "Sql" },
"ConnectionStrings": {
  "Cardex": "Server=localhost\\SQLEXPRESS;Database=Cardex;Trusted_Connection=True;TrustServerCertificate=True"
},
"DevSeedOnStartup": true
```

If your server is different, **do not commit your change to that file** — override it locally instead, e.g. with an environment variable (double underscore = nesting):

```powershell
$env:ConnectionStrings__Cardex = "Server=MYSERVER\INSTANCE;Database=Cardex;Trusted_Connection=True;TrustServerCertificate=True"
```

(or `dotnet user-secrets set "ConnectionStrings:Cardex" "..." --project src/Cardex.Api`).

**No database at all?** Set `Persistence:Provider` to `InMemory` (same env-var trick: `$env:Persistence__Provider = "InMemory"`). Everything works, the data is lost when the API stops.

`DevSeedOnStartup: true` makes the API, on every start, make sure the dev users exist and — **only if the register is empty** — add three demo requests (one issued card, one waiting for the supervisor, one waiting for the e-commerce approver).

### 4. Run it

Two terminals, from the repo root (start the API first):

```bash
dotnet run --project src/Cardex.Api   # http://localhost:5380
dotnet run --project src/Cardex.Web   # http://localhost:5399  (opens the browser)
```

Or start both projects from Visual Studio (`Cardex.sln`, multiple startup projects).

## Dev users — switching who you are

In Development (`Auth:Mode` = `Dev` in `appsettings.Development.json`) there is no sign-in: the web app acts as **one user** at a time and sends that user's id to the API in the `X-Cardex-User-Id` header. To try the real **sign-in by e-mail code** locally start the web app with `$env:Auth__Mode = "EmailCode"`, open the app, enter a seeded address such as `jana.cista@cardex.test` (the `cardex.test` domain is allowed by the dev seed) and read the code in the API console (`[fake mail body]`, `Mail:LogBodies`).

**Quickest: the DEV switcher in the top bar.** In Development a dashed *DEV* dropdown sits left of your name — pick another user and the app reloads as that person. The choice applies to the whole web process (all browser tabs) and is forgotten when the web app restarts. It is a developer tool and is not shown outside Development.

The user the web app **starts** as is set by `ActiveDevUser` (restart the web app after changing it; the API keeps running):

```powershell
# a) for this terminal only — no file change
$env:ActiveDevUser = "pavel.miler"
dotnet run --project src/Cardex.Web

# b) permanently on your machine: edit "ActiveDevUser" in src/Cardex.Web/appsettings.Development.json (do not commit it)
```

The top bar shows the role **and the approver functions** of the current person, e.g. *Requester · Supervisor*. Supervisor and e-commerce approver are not roles: a person gets the function (and the **To approve** menu item) when requests name them.

| `ActiveDevUser` | Role | What you see / can do |
|-----------------|------|-----------------------|
| `jana.cista` | Requester, with nothing at all | a brand-new user: no cards, no requests, nobody names her as approver — sees the first-visit screen with one "Request a card" button and a two-item menu. Start here to test the whole flow from zero; her supervisor is `pavel.miler` |
| `josef.novak` | Requester | own cards and requests; requests a card (company SPA); his supervisor is `pavel.miler` |
| `pavel.miler` | Requester + supervisor of Josef | own cards; **To approve** list with Josef's requests; his own supervisor is `head.approver` |
| `marie.vesela` | Requester | own cards; company PRE, e-commerce approver is a different person (`other.head@cardex.test`, who has no account) |
| `head.approver` | Requester + e-commerce approver | **To approve** list for e-commerce requests, approves Pavel's requests |
| `marta.processor` | Processor (Card Office) | all requests and cards, green/orange grid, filter + export, processing panel, completing requests |
| `cardex.admin` | Administrator | everything the processor can, plus **Administration → Users & roles** (add users, change roles, deactivate) |

The menu adapts to the person: a plain requester sees only *My cards & requests* and *New request*; *To approve* appears only while something waits for that person's decision; *Administration* only for administrators.

**Roles are managed in the application**, not in files: sign in as an administrator → *Users & roles*. Real users (anyone who is not in the dev list) are added there; the user name is the login key. An administrator cannot demote or deactivate themselves, and the last active administrator cannot be removed.

The users must exist in the database: `003_SeedData.sql` creates them and the API seeder re-checks them on every start. The ids in `appsettings.Development.json` (`DevUsers`) and `database/003_SeedData.sql` / `DevSeedData.cs` must stay identical. To add a dev user, add it in all three places.

### Try the whole flow (about 3 minutes)

1. `jana.cista` (or `josef.novak`) → **Request a card** / **New request** (the form is prefilled) → **Submit for approval**.
2. Switch (DEV dropdown) to `pavel.miler` → **To approve** → open the request → **Approve**.
3. Switch to `marta.processor` → open the request (status *Approved*, an orange row) → enter the last 4 digits of the card and a handover date → **Save & mark completed**. The row turns green.
4. Switch back to the requester → the card tile now offers **Change / block**. Try a limit change, or block the card with *prepare a new card after the block*.
5. For an e-commerce request tick *e-commerce* in the form; after Pavel it also needs `head.approver`.

## What is fake (until the real systems are connected)

| Part | Now | Real system |
|------|-----|-------------|
| Companies and bank accounts | `FakeClubRegistryClient` (hard-coded) | club registry |
| User directory (supervisor, e-commerce approver, holder data) | `FakeUserDirectoryClient` (hard-coded for josef, marie, pavel) | HR directory |
| Mail (sign-in codes, approver notices, mail to the bank) | `InMemoryMailSender` — **nothing is sent**, see the API console (`[fake mail] …`) | an SMTP sender |
| Authentication | sign-in by e-mail code (allowed domains); in Development a user switcher; users and roles live in the `Users` table, managed by administrators | plus Microsoft single sign-on for organisation staff |

The fakes live in `src/Cardex.Infrastructure/Integrations/FakeIntegrations.cs` and are intentionally kept for local development and tests.

Configuration worth knowing (`src/Cardex.Api/appsettings*.json`):

| Setting | Meaning |
|---------|---------|
| `Storage:RootPath` | folder for uploaded attachments; empty = a `cardex-storage` folder in the system temp directory. Set it to keep files between runs |
| `MailRouting:BankAddress` / `ProcessorAddress` | recipient and copy of the "approved request" mail (fake for now) |
| `ApiBaseUrl` (Web) | where the web app finds the API, default `http://localhost:5380/` |

## Troubleshooting

| Symptom | Cause / fix |
|---------|-------------|
| API crashes at start: *Cannot open database* / login failed / *There is already an object named ...* | wrong connection string (step 3), or the database was created by the old SQL scripts — drop it (see database/README.md) and start the API again |
| Web shows *The data could not be loaded* | the API is not running or `ApiBaseUrl` is wrong |
| Web shows an empty register / 404 for a user | the active dev user does not exist in the database — start the API with `DevSeedOnStartup=true` (Development default) |
| Demo data missing | demo requests are only added into an **empty** register; clear the tables or recreate the database |
| Build error *file is locked by Cardex.Web* | stop the running web/API process before rebuilding |

## Tests

```bash
dotnet test Cardex.sln
```

`Cardex.Infrastructure.Tests` also runs the EF repositories against a real SQL Server. They create and migrate their own database `CardexTests` on `localhost\SQLEXPRESS` (override with the environment variable `CARDEX_TEST_SQL`), delete the rows they create, and are **skipped** when no SQL Server is reachable.

| Project | What it covers |
|---------|----------------|
| `Cardex.Application.Tests` | domain/application rules and the documentation checks (`DocumentationTests`) |
| `Cardex.Infrastructure.Tests` | the services with the real EF repositories on the in-memory store (request flows, sign-in by code, Microsoft sign-in, allowed domains), the provider/mail wiring, and the **SQL Server tests** (see above) |
| `Cardex.Api.Tests` | the **real API started in memory** (`WebApplicationFactory`): the shared key, how the user header is turned into a user, the sign-in endpoints end to end, and the startup guards that refuse a weak setup outside Development. Needs no database |
| `Cardex.Web.Tests` | the small pieces of the web app: where a sign-in may send the person (open-redirect protection), the sign-in cookie, who is acting, the key handler. The Razor pages themselves have no tests |

## Documentation

Two kinds, kept apart on purpose:

- **`docs/`** — how the application **behaves**, for the business and the users: [`docs/business/`](docs/business/) (complete, the source of truth) and [`docs/help/`](docs/help/) (one guide per role, the source of the future in-app Help). Start at [`docs/README.md`](docs/README.md).
- **Developer documentation** — how it is **built**: this README, `CLAUDE.md`, `PERMISSIONS.md`, `database/README.md`, `AI/`.

**Documentation is part of every feature.** Whoever changes something a user or the business can notice updates `docs/` in the same change — the procedure is [`AI/Skills/documentation-upkeep.md`](AI/Skills/documentation-upkeep.md), and `dotnet test --filter DocumentationTests` fails when the documentation falls behind the application.

## AI tooling

Different developers use different AI tools, so project knowledge is kept in two places that **must stay in sync**:

- **`CLAUDE.md`** — auto-loaded by Claude Code; condensed rules + Claude-specific setup (`.claude/agents/`, `/feature-done`, `/develop-feature`).
- **`AI/Architect.md`** and **`AI/Skills/*.md`** — full, tool-agnostic spec and conventions. Point Cursor/Copilot/etc. at these.

Run `/develop-feature <task>` in Claude Code to have a feature built end to end by four agents, each in its own lane — planner, reviewer (plan), developer, tester, reviewer (code) — with at most 3 plan-review rounds and 3 repair cycles; the result stays uncommitted for you (`AI/Skills/develop-feature-workflow.md`).

Run `/feature-done` in Claude Code after finishing a feature yourself — review + tests via the `cardex-code-reviewer` and `cardex-test-writer` subagents.

## Libraries (free licenses only)

Radzen.Blazor (MIT), Entity Framework Core (SqlServer, InMemory; MIT), Microsoft.Data.SqlClient, Microsoft.AspNetCore.OpenApi. No AutoMapper — static mappers in `Application/Mappings/`.
