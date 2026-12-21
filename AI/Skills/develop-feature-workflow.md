# Skill: Develop-feature workflow (planner → reviewer → developer → tester → reviewer)

A feature is built by **four roles, each responsible only for its own stage**, and one **orchestrator** that moves the work between them. This file is the tool-agnostic description; in Claude Code it runs as `/develop-feature <task>` (`.claude/skills/develop-feature/SKILL.md` + `.claude/agents/{planner,developer,tester,reviewer}.md`). Other AI tools can follow the same roles by hand: run one role per session and exchange only the files below.

## Roles — and what each one must never do

| Role | Does | Skill it follows | Writes | Never |
|---|---|---|---|---|
| **Planner** | Understands the task, finds the nearest precedent in the code, answers every CARDEX decision, writes the plan with acceptance criteria, steps, test plan and docs | [plan-feature.md](plan-feature.md) | `plan.md` only | writes or changes code, tests or docs; runs builds that change files |
| **Reviewer** (plan mode / code mode) | Judges the plan, later the code, independently; gives a verdict | [review-code.md](review-code.md) | `plan-review.md` / `code-review.md` only | edits code, tests, docs or the plan; fixes findings itself |
| **Developer** | Implements the approved plan — production code, migrations, UI, documentation; fixes test failures and review findings | [implement-feature.md](implement-feature.md), [documentation-upkeep.md](documentation-upkeep.md), [ui-design-system.md](ui-design-system.md) | source under `src/`, `docs/`, `AI/` + `implementation.md` | plans or re-scopes; writes new tests; declares the work done |
| **Tester** | Writes and updates tests, runs build and tests, checks every acceptance criterion; gives PASS / FAIL / BLOCKED | [write-test.md](write-test.md) | files under `tests/` + `test-results.md` | changes production code, docs or the plan; plans; reviews style |
| **Orchestrator** | Starts each role in turn, reads the verdict from its file, counts rounds, stops when a rule says stop, writes the summary | this file | `task.md`, `state.json`, `summary.md` | plans, implements, tests, reviews or approves anything itself |

The separation is checked, not trusted: after a read-only role (planner, reviewer) runs, any change of a repository file stops the workflow; after the tester runs, any change outside `tests/` stops it.

## Artifacts — `.claude/workflow/current/` (git-ignored)

| File | Written by | Status line |
|---|---|---|
| `task.md` | orchestrator (task verbatim + `## Clarifications`) | — |
| `plan.md` | planner | `Status: READY` / `Status: NEEDS_CLARIFICATION` |
| `plan-review.md` | reviewer, plan mode | `Verdict: APPROVED` / `Verdict: CHANGES_REQUIRED` |
| `implementation.md` | developer | — (`## Cycle N` per repair) |
| `test-results.md` | tester | `Status: PASS` / `Status: FAIL` / `Status: BLOCKED` |
| `code-review.md` | reviewer, code mode | `Verdict: APPROVED` / `Verdict: CHANGES_REQUIRED` |
| `summary.md`, `state.json` | orchestrator | — |

Earlier runs are moved to `.claude/workflow/archive/<yyyyMMdd-HHmmss>/`.

## Flow

1. Preflight: clean working tree; on `main` create `feature/<slug>`.
2. Planner → `plan.md`. `NEEDS_CLARIFICATION` → the user answers one numbered round of questions (each with a recommended answer), answers go to `task.md`, planner again.
3. Reviewer (plan) → `APPROVED` → step 4; `CHANGES_REQUIRED` → planner again; **at most 3 plan-review rounds**, then ask the user.
4. Developer → code + docs + `implementation.md`.
5. Tester → `PASS` → step 6; `FAIL` → back to the developer (repair cycle); `BLOCKED` → stop and report the missing infrastructure.
6. Reviewer (code) → `APPROVED` → summary; `CHANGES_REQUIRED` → back to the developer (repair cycle), then tester and reviewer again.
7. **At most 3 repair cycles** in total; a fourth needs the user.

## Hard rules for every role

- Nobody commits, pushes, opens a PR, changes secrets (`appsettings*.json` credentials, `Api:SharedKey`, `SignIn:CodePepper`), applies a migration to a real database or deploys. The result stays uncommitted for the user.
- `contracts/contract.yaml` is never edited by hand; an applied migration is never edited.
- The rules of `CLAUDE.md` / `AI/Architect.md` apply to every stage (Clean Architecture, EF Core only, audit, permissions via `RolePermissions` / `RequestAccessService`, privacy of card data, English UI, documentation with the feature).
- A role reads its inputs from the artifact files and the repository — not from another role's chat reply.

## Relation to `/feature-done`

`/feature-done` (agents `cardex-code-reviewer`, `cardex-test-writer`) stays: it is the quick check after a feature you built yourself. `/develop-feature` builds the feature end to end with the four roles. Both use the same checklists ([review-code.md](review-code.md), [write-test.md](write-test.md)).
