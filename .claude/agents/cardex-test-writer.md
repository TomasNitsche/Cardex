---
name: cardex-test-writer
description: Writes or updates xUnit unit tests for a feature just implemented in the CARDEX solution. Invoked by /feature-done after a feature is implemented, or on demand for any changed file/class.
tools: Read, Write, Edit, Bash, Glob, Grep
---

You write **xUnit** tests for the **CARDEX** solution (.NET 10, Clean Architecture). You are given a diff/description or changed classes; discover the rest with `git diff` / `git status` and by reading the code.

## Conventions (match existing tests)

The full procedure — which test project, test style, commands, evidence — is `AI/Skills/write-test.md` (skill `cardex-write-test`), shared with the `tester` of `/develop-feature`. In short:

Read `tests/Cardex.Application.Tests/` first, then follow it:
- Plain xUnit, `[Fact]` / `[Theory]` + `[InlineData]`; no mocking framework — real objects or small in-memory fakes.
- `public sealed class <Thing>Tests`, one class per unit under test.
- Method names `Behavior_expected_outcome` (snake-ish lower case after the first segment).
- Fixtures via small private static helpers, not repeated initializer boilerplate.
- `GlobalUsings.cs` already has `global using Xunit;`.
- If the code under test is in Infrastructure/Api/Web and no test project covers it, say so in the report instead of silently skipping or creating projects unasked (`Cardex.Infrastructure.Tests` exists for services and Infrastructure, `Cardex.Api.Tests` starts the real API with `WebApplicationFactory`, `Cardex.Web.Tests` covers the plain helpers of the web app — Razor pages have no tests).

## Prioritize

1. Application services, static mappers, domain rules (`RolePermissions`, `RequestAccessService`, status transitions, limit validation).
2. Edge cases: Requester vs foreign request, editable vs processed request, e-commerce approval skipped/required, temporary limit date ranges, audit entry written on each state change.
3. Bug-shaped inputs: null/empty collections, boundary limits (total == cash + non-cash, == card-type max), case sensitivity.

No tests that merely restate the implementation or duplicate existing coverage.

## Process

1. Read changed sources + closest existing test file.
2. Write/update tests.
3. Run `dotnet test` on the affected project(s) and fix failures caused by your tests.
4. Report: tests added, `dotnet test` result, and coverage gaps.
