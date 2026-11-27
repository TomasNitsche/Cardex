# Cardex — Database & Entity Framework Core migrations

Data access = **Entity Framework Core** (SQL Server) with **migrations**. There are no stored procedures and no hand-written SQL scripts: a schema change is a code change plus a generated migration, applied automatically.

| Where | What |
|-------|------|
| `src/Cardex.Infrastructure/Persistence/CardexDbContext.cs` | the model |
| `.../Persistence/Configurations/` | table, column, index and key mapping (the domain entities carry no EF attributes) |
| `.../Persistence/Repositories/` | the four repositories (`CardRequest`, `User`, `Document`, `Audit`) — the same for both providers |
| `.../Persistence/Migrations/` | generated migrations — **never edit an applied migration**, add a new one |
| `.../Persistence/CardexDbContextFactory.cs` | used by `dotnet ef` at design time (connection from env `CARDEX_CONNECTION`, default `localhost\SQLEXPRESS`, database `Cardex`) |

## Providers

`Persistence:Provider` = `Sql` (SQL Server, connection string `ConnectionStrings:Cardex`) or `InMemory` (default; the EF in-memory store — no database, data is lost on restart). The repositories are written once; do not add provider-specific queries. The only exceptions are two in-memory gaps handled inside the repositories (e-mail/user-name comparison is case-insensitive on SQL Server by collation, so the in-memory branch lowers both sides; request numbers are assigned by the repository because there is no identity column). The in-memory store does not enforce unique indexes or foreign keys and has no identity column (the repository numbers requests itself), so constraints are covered by the tests against a real SQL Server.

## Startup behaviour

- `Persistence:Provider=Sql` and `Database:AutoMigrate=true` → the API applies pending migrations on start (creating the database if needed). This is on in `appsettings.Development.json`. In test/production set it with the environment variable `Database__AutoMigrate=true` **only if the application's database account may change the schema**; otherwise apply migrations in the deployment (see below).
- `DevSeedOnStartup=true` adds the dev users and three demo requests (only into an empty register).
- A failed migration stops the start on purpose.

## Add a table, column or index

1. Change the entity in `Cardex.Domain` and its configuration in `Persistence/Configurations/`.
2. Create the migration (repo root; stop the running API first):

   ```powershell
   dotnet ef migrations add <Name> --project src/Cardex.Infrastructure --startup-project src/Cardex.Api --output-dir Persistence/Migrations
   ```

   Needs the tool once: `dotnet tool install --global dotnet-ef`.
3. Read the generated migration and its `Designer`/snapshot diff — they are reviewed like any other code.
4. Use it in the repository / service and add tests (`Cardex.Infrastructure.Tests`).
5. Start the API (or run `dotnet ef database update ...`) — the migration is applied.

Revert the last, not yet applied migration: `dotnet ef migrations remove` (same projects).

## Deployment

Migrations travel with the application. The pipeline builds and deploys the application; on start it applies the pending migrations (`Database__AutoMigrate=true`) — nobody runs SQL by hand. If production must not let the application change the schema, generate a script instead and let the deployment run it:

```powershell
dotnet ef migrations script --idempotent --project src/Cardex.Infrastructure --startup-project src/Cardex.Api --output cardex-migrations.sql
```

## Old databases (created by the former SQL scripts)

They have the same tables but no `__EFMigrationsHistory` table, so the first migration would fail with *There is already an object named ...*. Drop the development database once (`DROP DATABASE Cardex`) and let the API create it again. (Alternative that keeps the data: create `__EFMigrationsHistory` and insert the `InitialCreate` row by hand — only worth it for data that cannot be recreated; there is none in production yet.)

## Tables

```
Users             — users and base roles (1 Requester, 2 Processor, 3 Administrator); CreatedAt filled by the database
CardRequests      — one row per request; after completion it is the register entry of the card
RequestAccounts   — assigned accounts (max 4, ordered by Position) of a request; the main account is two columns of CardRequests
RequestDocuments  — metadata of attached files (bytes live in Storage:RootPath)
AuditEntries      — history of a request (also sign-ins and administration changes, without a request)
AllowedDomains    — company e-mail domains whose people may sign in (unique, lower case)
SignInCodes       — one row per sign-in code request: hash only, expiry, attempts, client IP; purged after a day
```

`CardRequests.Number` is an IDENTITY — the human-friendly request number; it is never written after creation. Only the **last 4 digits** of a card are stored (`CardLast4`). The `InitialCreate` migration reproduces the schema of the former SQL scripts (tables, columns, types, keys, indexes, foreign keys); the only difference is that the column defaults (`DEFAULT (0)` and similar) are gone — EF always supplies the values.

## Seeding

| Source | What | When |
|--------|------|------|
| `DevSeedData.cs` + `DevSeedService` | users (idempotent) + 3 demo requests, **only into an empty register** | API startup when `DevSeedOnStartup=true`; works for both providers |

The web app's `DevUsers` use the ids from `DevSeedData` — keep them in sync.

## Tests

`Cardex.Infrastructure.Tests` runs the repositories on the in-memory store (all flow tests) and `SqlPersistenceTests` against a real SQL Server: it creates and migrates its own database `CardexTests` (override with env var `CARDEX_TEST_SQL`), removes the rows it creates, and is **skipped** when no server is reachable — a skipped run proves nothing about SQL Server.

## Verification

```sql
USE Cardex;
SELECT Number, Status, LastName, CardLast4 FROM dbo.CardRequests ORDER BY Number;
SELECT * FROM dbo.AuditEntries ORDER BY At;
SELECT * FROM dbo.__EFMigrationsHistory;
```
