# Skill: Implement a feature (CARDEX)

The checklist for writing production code in this repository. Used by the **developer** of the develop-feature workflow ([develop-feature-workflow.md](develop-feature-workflow.md)) and by anyone implementing a feature by hand. It does not repeat the rules — it points to them and lists what is easy to forget. Ground truth: `CLAUDE.md`, [architecture-overview.md](architecture-overview.md), [coding-conventions.md](coding-conventions.md), [domain-and-workflow.md](domain-and-workflow.md), [ui-design-system.md](ui-design-system.md).

## Order of work (follow the plan's steps; this is the usual shape)

1. **Domain** (`Cardex.Domain`): entity / enum changes; no dependencies.
2. **Persistence**: entity configuration in `Persistence/Configurations`, a new migration (`dotnet ef migrations add <Name> --project src/Cardex.Infrastructure --startup-project src/Cardex.Api --output-dir Persistence/Migrations`, see `database/README.md`) — never edit an applied one; the repository stays one EF Core implementation for both providers; in-memory-only branches only where the store lacks a feature, commented.
3. **Application**: interface in `Interfaces/{Repositories|Services|Integrations}`, DTOs, static mapper in `Mappings/`, rules in services or pure static classes (like `RequestWorkflow`, `RequestChanges`, `CardRequestValidator`); validation in Application, never only in the UI.
4. **Audit**: every state change, upload, approval and mail sent writes an `AuditEntry`.
5. **Permissions**: only through `RolePermissions` / `RequestAccessService` — no `if (role == ...)` in controllers or Razor.
6. **API**: thin controller; `contracts/contract.yaml` regenerates on build — never edit it.
7. **Web**: Radzen components and the shared components in `Components/Shared`; `X.razor` + `X.razor.cs` (no `@code`); no `@rendermode` on pages; colours via the tokens in `cardex.css` / `radzen-theme.css`; English texts; calls through `CardexApiClient`.
8. **Privacy**: card numbers as last 4 digits only; never log attachment contents, codes or secrets.
9. **Documentation** in the same change ([documentation-upkeep.md](documentation-upkeep.md)): `docs/business/`, the `docs/help/<audience>.md` of each affected role, `not-yet-implemented.md`, screenshot catalogue/task. Architecture changes also in `AI/Architect.md` **and** `CLAUDE.md` (keep them in sync).
10. **Build**: `dotnet build Cardex.sln` with no errors and no new warnings.

## Tests

In the develop-feature workflow **the tester owns the tests** — the developer does not write new tests. The only exception: when a change of a signature breaks the compilation of existing tests, the developer makes them compile again without changing what they assert, and reports it as a deviation. Working alone (outside the workflow), write the tests yourself with [write-test.md](write-test.md).

## Boundaries

- Implement the approved plan, nothing more. If the plan turns out wrong or impossible, do the minimum safe thing and report it as a deviation — no redesign on your own.
- New NuGet packages only with a free/OSS licence and without known vulnerabilities.
- Minimal, targeted diffs; match the formatting of the touched file.
- Never commit, push, open a PR, change secrets, migrate a real database or deploy.
