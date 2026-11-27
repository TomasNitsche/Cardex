---
name: cardex-documentation
description: Keeps the CARDEX business documentation (docs/business), the role-specific Help sources (docs/help) and the interactive-guide screenshot catalogue and tasks correct, and catches up documentation that an earlier change forgot. Use after any new, changed or removed behaviour that a user or the business can notice (screens, labels, statuses, rules, roles, permissions, notifications, process steps) and whenever the user asks to write or update the business documentation, the help, to check that the documentation is up to date, or to create a screenshot task.
---

Follow `AI/Skills/documentation-upkeep.md` exactly — it is the single, tool-agnostic source of this procedure. Read it first, then:

1. **Catch up first (section 6c):** run `powershell -ExecutionPolicy Bypass -File scripts/Check-DocumentationDrift.ps1`. If earlier changes were committed without documentation, include them in this round — it is not a blocker, it is caught up with the next change.
2. List what changed for the user.
3. Update `docs/business/` completely, then the `docs/help/<audience>.md` of each affected role (only that role's own capabilities).
4. Interactive guide (section 6b of the skill): update the screenshot catalogue in `docs/interactive-guide/PLAN.md`; if a screenshot must be taken or re-taken, create `docs/interactive-guide/tasks/Task-create-new-screenshots-<YYYYMMDD>-<slug>.md` from `TEMPLATE.md`, list it in `tasks/README.md`, and mark affected steps `"stale": true` in `guide.json` if it exists. Never invent a screenshot.
5. Keep `docs/business/not-yet-implemented.md` honest, set `reviewed:` to today in every touched file and record the new synchronisation point in `docs/documentation-sync.md`.
6. Run `dotnet test tests/Cardex.Application.Tests --filter DocumentationTests` and fix the documentation until it passes.
7. In your answer say which documents you updated (and which earlier changes you caught up) and, in its own sentence, whether the team has to deliver screenshots (name the task file).
