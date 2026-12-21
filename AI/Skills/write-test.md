# Skill: Write and run tests (CARDEX)

Where a test goes in this repository, how it looks and how to run it with exact evidence. Used by the **tester** of the develop-feature workflow ([develop-feature-workflow.md](develop-feature-workflow.md)), by the `/feature-done` test writer (`cardex-test-writer`) and on demand. In the workflow the tester **only tests**: it writes files under `tests/` and never changes production code — a production bug is a FAIL for the developer.

## 1. Scope

Read what changed: `git status`, `git diff` (and `git diff main...HEAD` if work is committed). In the workflow also `task.md` and the plan's **Test plan** — it says what the tests must prove. Do not trust `implementation.md`; check the code.

## 2. Pick the test project

| What changed | Where the test goes |
|---|---|
| Pure rules in Application (`RequestWorkflow`, `RequestChanges`, `RequestProgress`, `CardRequestValidator`, `RolePermissions`, `RequestAccessService`, mappers, `RegisterExcelExporter`) | `tests/Cardex.Application.Tests` — plain unit test next to the closest one |
| Services with repositories, flows through `CardRequestService`, sign-in, user admin, in-memory/EF repositories, integrations | `tests/Cardex.Infrastructure.Tests` — real service on `TestDb` (EF in-memory) with fakes (`InMemoryMailSender`, `FakeClubRegistryClient`, `FakeUserDirectoryClient`); SQL Server tests are `[SkippableFact]` and skip without a server |
| API behaviour (shared key, user header, sign-in endpoints, startup guards) | `tests/Cardex.Api.Tests` — the real API in memory (`WebApplicationFactory`) |
| Small web helpers (return URL, sign-in cookie, user accessor, key handler) | `tests/Cardex.Web.Tests` |
| Razor pages, CSS, layout | No unit test exists for pages. Say so; if browser preview tools are available, verify in the running app (`.claude/launch.json`: `cardex-api` + `cardex-web`) and record what you saw as evidence |
| Documentation (`docs/`) | `DocumentationTests` in `Cardex.Application.Tests` |

Before writing, read two existing tests in the chosen project in full and copy their shape:
- xUnit, `public sealed class <Thing>Tests`, `[Fact]` / `[Theory]` + `[InlineData]`;
- method names `Behavior_expected_outcome`;
- no mocking framework — real objects and small in-memory fakes; fixtures via small private static helpers;
- `GlobalUsings.cs` already has `global using Xunit;`.

Do not introduce a new library or test style, do not create a new test project unasked, do not duplicate coverage. Cover the happy path, the edge the change touches (requester vs another person's request, editable vs processed, e-commerce required/skipped, limit boundaries `total == cash + non-cash` and `== card-type max`, temporary-limit dates, null/empty, case of e-mails) and every acceptance criterion. Assertions that depend on culture (number/date formatting) or HTML encoding must be written so they pass on any machine.

## 3. Run

```
dotnet restore Cardex.sln
dotnet build Cardex.sln
dotnet test tests/<Project> --filter "FullyQualifiedName~<NewTestClass>"
dotnet test Cardex.sln
dotnet test tests/Cardex.Application.Tests --filter DocumentationTests
```

The full suite can exceed two minutes — give it a long timeout or run it in the background. Skipped SQL tests are not failures; say they were skipped. If required infrastructure is missing, the result is BLOCKED — never claim tests passed that did not run.

## 4. Report

Exact evidence, not a summary: every command, its exit code, the `Passed/Failed/Skipped` totals line; for each failure the test name and the first lines of the assertion message/stack with the suspected cause; each acceptance criterion → the test (or browser evidence) → pass/fail; the test files added or changed with one line per new test; what is not covered and why.

In the workflow, `Status: PASS` only when the build is clean, every test that ran passed and every acceptance criterion has evidence.
