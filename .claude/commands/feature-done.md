---
description: Run code review and unit-test generation for a just-finished feature in CARDEX
argument-hint: [optional: short feature description or path/branch scope]
---

You are orchestrating the end-of-feature check for the **CARDEX** solution. The user just finished a feature and invoked `/feature-done $ARGUMENTS`.

## 1. Scope the change

- Run `git status` and `git diff` (and `git diff <base-branch>...HEAD` if already committed) to find the real changed files. `$ARGUMENTS` may narrow scope but verify against git output.
- If nothing changed, say so and stop.
- Build a short concrete summary (files, layers, what the feature does) — the subagents start without context, so pass them the summary and the diff.

## 2. Fan out in parallel

Launch both in a single message with two `Agent` calls:

- `subagent_type: "cardex-code-reviewer"` — summary + diff + touched layers; review against CARDEX architecture/conventions, report via `ReportFindings`.
- `subagent_type: "cardex-test-writer"` — summary + diff + new/changed classes; add/update xUnit tests and report results and gaps.

## 2b. Documentation check (you, while the subagents run)

First run `scripts/Check-DocumentationDrift.ps1` — documentation forgotten in earlier commits is caught up now, together with this change (it is not a blocker; skill section 6c). Then follow `AI/Skills/documentation-upkeep.md` (Claude Code: skill `cardex-documentation`) against the same diff: did the change alter anything a user or the business can notice? If yes, `docs/business/` and the `docs/help/<audience>.md` of each affected role must be updated (and `not-yet-implemented.md` kept honest). If a screen changed, also update the screenshot catalogue and create a screenshot task (`docs/interactive-guide/tasks/`, skill section 6b) and tell the user explicitly that the team has to deliver screenshots. Then run `dotnet test tests/Cardex.Application.Tests --filter DocumentationTests`. Update the documents yourself, in this change where possible (what cannot be done now is caught up with the next change, section 6c). If nothing user-visible changed, say so explicitly in the summary.

## 3. Synthesize

One consolidated summary: review findings by severity (file/line + fix) or "no findings"; tests added with the `dotnet test` result and gaps. Put serious findings or failing tests at the top. Do not silently apply suggested fixes unless the user asked.
