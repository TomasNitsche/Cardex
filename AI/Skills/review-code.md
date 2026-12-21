# Skill: Review a plan or a code change (CARDEX)

The checklist for judging a plan or a diff against CARDEX's own rules plus ordinary correctness, ending in an explicit verdict. Used by the **reviewer** of the develop-feature workflow ([develop-feature-workflow.md](develop-feature-workflow.md)) in plan mode and code mode, by the `/feature-done` reviewer (`cardex-code-reviewer`) and on demand. `CLAUDE.md` is the rulebook — read it first. A reviewer **only reviews**: it never edits code, tests, documentation or the plan, and never fixes a finding itself. Do not pad: a clean change gets an empty findings list.

## Plan mode

Input: `task.md` and `plan.md`. Check:

- Every requirement and acceptance criterion of the task maps to a plan step **and** a test in the test plan.
- The plan names its precedent and the paths exist (verify with Glob/Read); it does not invent a new pattern where the solution already has one.
- Every decision of [plan-feature.md](plan-feature.md) section 3 is answered explicitly (roles/access, workflow and statuses, data and migration, audit, notifications/mail, privacy, UI mode, API, documentation) — nothing is decided silently.
- The scope is the smallest that meets the task.
- The docs to update are listed (`docs/business/`, `docs/help/<audience>.md`, screenshot task when a screen changes).
- Nothing requires a forbidden action (commit, push, PR, secrets, migrating a real database, deploy).

## Code mode

Input: `task.md`, `plan.md`, `implementation.md`, `test-results.md` and the full diff (`git status`, `git diff`; read new files in full, not just hunks). Check:

**Layering**
- `Cardex.Domain` references nothing; `Cardex.Application` does not reference Infrastructure/Api/Web.
- New interfaces in `Cardex.Application/Interfaces/{Repositories|Services|Integrations}`; controllers stay thin.

**Project rules**
- No AutoMapper/reflection mapping — static `*Mapper.cs` in `Application/Mappings`.
- EF Core only: one repository implementation for both providers in `Persistence/Repositories`, configuration in `Persistence/Configurations`, registered in `DependencyInjection.cs`; no raw SQL, no provider-specific queries (except the commented gaps of the in-memory store: case-insensitive collation and identity numbering); schema change = a new migration, an applied one is never edited.
- `AuditEntry` on every state change, upload, approval and mail sent.
- Permissions only via `RolePermissions` / `RequestAccessService`; a Requester never reads or edits another person's request or a request already processed.
- Privacy: card numbers last 4 digits only; no attachment contents, sign-in codes or secrets in logs, subjects or the database.
- Web: global render mode only (no `@rendermode` on pages), Radzen + shared components, `X.razor` + `X.razor.cs` with no `@code`, colours via tokens, English UI text.
- `contracts/contract.yaml` not hand-edited; new NuGet packages free/OSS and not vulnerable; minimal diffs.

**Correctness**
- Null/empty handling, limit rules (total ≤ cash + non-cash, ≤ card-type maximum), status transitions (`RequestWorkflow`), edit restarting approval, e-commerce approval required/skipped, temporary limit dates, unhandled integration failures (mail), races (double Send to bank), async misuse.

**Tests and docs**
- The test plan was implemented and the tests assert the acceptance criteria (not just restate the code); `test-results.md` says PASS with real totals.
- Documentation ([documentation-upkeep.md](documentation-upkeep.md)): every user-visible change in `docs/business/` and the help of each affected role; a help file never explains another audience's powers; labels match the screen; screenshot catalogue/task when a screen changed. In the develop-feature workflow missing docs are **Major** (docs are part of done). In `/feature-done` they are low severity and may be caught up with the next change (section 6c).

**Plan fidelity**
- Deviations from the plan are reported in `implementation.md` and justified; an unreported deviation is a finding.

Verify each finding against the current file before reporting it (diff hunks go stale). Outside the workflow you may run `dotnet build Cardex.sln` to confirm a suspicion (the workflow reviewer relies on `test-results.md` instead); you never edit source files.

## Severity

- **Critical** — wrong data, security/permission hole, personal-data leak, data loss, crash, broken build, a forbidden action.
- **Major** — requirement or acceptance criterion not met, missing tests for new behaviour, layering or documented project-rule violation, stale documentation, unreported deviation.
- **Minor** — convention or readability issue that does not change behaviour.

## Verdict

`APPROVED` only when there is no Critical and no Major finding; otherwise `CHANGES_REQUIRED`. Minor findings never block. Write the verdict on its own line exactly as `Verdict: APPROVED` or `Verdict: CHANGES_REQUIRED`, then the findings, most severe first:

```
### [Critical|Major|Minor] <one-line summary>
- Where: <path>:<line>
- Problem: <what is wrong>
- Scenario: <concrete input/state -> wrong result>
- Fix: <what to change>
```

On a repeated review, first go through every finding of the previous review and say whether it is resolved.
