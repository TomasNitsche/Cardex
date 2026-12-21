# Skill: Plan a feature (CARDEX)

How to turn a task into an implementation plan in this repository. Used by the **planner** of the develop-feature workflow ([develop-feature-workflow.md](develop-feature-workflow.md)); usable on its own whenever a plan is wanted before coding. The planner **only plans**: it reads the repository and writes the plan, it never changes code, tests or documentation.

## 1. Read first

- `CLAUDE.md`, `AI/Architect.md` — rules and architecture (the business input is distilled into `AI/Architect.md`; do not plan against your memory of it).
- `AI/Skills/domain-and-workflow.md` — roles, request types, statuses, approval route.
- `AI/Features/*.md` — if one matches the task, it is the spec (and its progress log says what is done).
- `docs/business/*.md` — how the application behaves today (`not-yet-implemented.md` lists the known gaps).

## 2. Find the nearest precedent

Before deciding anything, find the closest existing feature and follow it end to end — entity → configuration/migration → repository → service → DTO/mapper → controller → `CardexApiClient` → page → tests → docs. Name the real file paths you opened. Do not invent a new pattern when the solution already has one.

## 3. Answer every CARDEX decision explicitly

Each decision the task implies gets an answer and a reason in the plan (a sensible default backed by the precedent is fine — record it as an assumption):

| Area | Questions |
|---|---|
| Roles and access | Who sees / does it: Requester, Assistant, Approver, E-commerce approver, Processor (Card Office), Administrator? Through which `RolePermissions` / `RequestAccessService` rule? Can a requester reach another person's request? |
| Workflow | Which request types (New, Change, NewAfterBlock) and statuses does it touch? New transitions? Does an edit restart approval? Does it change the progress track / lanes? |
| Data | New fields or entities? Migration needed? Existing rows (defaults)? Both providers (`Sql`, `InMemory`) work? |
| Audit | Which state changes write an `AuditEntry`, with which action text? |
| Notifications and mail | Who is notified? What does the mail contain? What if sending fails? |
| Privacy | Card numbers only as last 4 digits; no attachment contents or ID data in logs. |
| UI | Which page/component; Radzen components and shared components; requester (tiles) vs processor (grid) mode; English texts. |
| API | New endpoint or change; `contracts/contract.yaml` regenerates on build. |
| Documentation | Which `docs/business/` and `docs/help/<audience>.md` files change; screenshot catalogue / task needed? (`documentation-upkeep.md`) |

Prefer the smallest change that meets the task; do not widen the scope. Never plan a commit, push, PR, secret change, migration of a real database or deployment (a migration is *added* as code only).

## 4. The plan

```
# Plan
Status: READY | NEEDS_CLARIFICATION

## Understanding        - the task in your own words; acceptance criteria as a numbered list
## Precedent            - existing code this follows (paths)
## Decisions            - every decision from section 3 with the answer and why (assumptions marked)
## Open questions       - only with NEEDS_CLARIFICATION: numbered, each with a recommended answer;
                          only questions whose answer materially changes the implementation
## Steps                - numbered; each: files to change/create, what changes, which criterion it serves
## Test plan            - per acceptance criterion: test project, test class, scenario (write-test.md)
## Docs                 - docs/business + docs/help files to update, screenshot task yes/no and why
## Risks
## Changes since last review   - only on a re-plan: each finding of plan-review.md -> how it is addressed
```

Use `NEEDS_CLARIFICATION` sparingly: only when no sensible default exists and the answer changes what gets built.
