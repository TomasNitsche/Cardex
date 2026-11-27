# Skill: Documentation upkeep (business documentation and in-app Help)

**Use this skill whenever you add, change or remove something a user or the business can notice.** The documentation in `docs/` is the source of truth for the business and — in the future — for the in-app **Help** section. If it is wrong, the Help is wrong.

**The aim is documentation in the same change as the feature — but it is not a hard gate.** If a change was committed without its documentation, that is caught up with the **next** change, together with whatever else is being changed (section 6c). What is not acceptable is leaving it behind for good. Before a release, the documentation must be fully caught up.

## 1. Trigger — when must documentation change?

Update the documentation if the change touches any of these (even when "only the UI" or "only a rule"):

- a screen, page, menu entry, button, field, label, or message the user sees,
- a process step, a status, a transition, who is notified, what is recorded in the history,
- a validation rule, a limit, a default value, a mandatory field,
- who may see or do something (roles, approver functions, permissions),
- an integration visible to the business (mail to the bank, directory, codebooks),
- something that was "not implemented yet" and now is (or the other way round),
- a colour, a badge or a sentence that carries meaning (lanes, the road of a request).

Do **not** touch the documentation for pure refactoring, performance, tests, build or infrastructure changes with no visible effect. When unsure, update it.

## 2. Where it goes

| What changed | Update |
|--------------|--------|
| Any behaviour (always first) | the matching file in `docs/business/` — complete and precise |
| Behaviour that a role actually does or sees | the `docs/help/<audience>.md` of **that role only** (see section 3) |
| New/removed role, approver function, permission | `docs/business/roles.md`, `docs/business/administration.md`, the help files of the affected audiences, and developer-side `PERMISSIONS.md` |
| Status, phase of the road, lane/colour, notification | `docs/business/statuses.md` (+ the help files that explain it to their audience) |
| New process or request type | a new `docs/business/process-*.md`, linked from `docs/README.md` and `docs/business/overview.md` |
| Something now implemented that was missing | remove it from `docs/business/not-yet-implemented.md`; add what is still missing |
| A new simulated/unfinished part | add it to `docs/business/not-yet-implemented.md` |
| A screen, flow or label that the **interactive guide** shows or will show | the screenshot catalogue and, when needed, a **screenshot task** — see section 6b |
| Technical design / architecture | `AI/Architect.md`, `AI/Skills/*.md`, `CLAUDE.md` (they must stay in sync) — **not** `docs/` |

Developer docs (`README.md`, `CLAUDE.md`, `AI/`, `PERMISSIONS.md`, `database/README.md`) describe how the system is built; `docs/` describes how it behaves. Do not mix them.

## 3. Audiences and separation (strict)

Every file in `docs/help/` has exactly one `audience`. A person is shown the help of **every audience that applies to them**, nothing else:

| Audience | File | Shown to |
|----------|------|----------|
| `requester` | `help/requester.md` | every user |
| `assistant` | `help/assistant.md` | users with the **Assistant** function (request cards for other people) |
| `approver` | `help/approver.md` | people who are approver or e-commerce approver of at least one request |
| `processor` | `help/processor.md` | processors and administrators |
| `administrator` | `help/administrator.md` | administrators |

Rules:

- **Never explain another audience's powers.** The requester help must not mention the register of all requests, completing requests, exporting, or user administration. The processor help must not mention user administration. The test `DocumentationTests` enforces a list of forbidden terms per audience — extend that list when a new capability appears.
- The requester may be told what **happens to their request** (e.g. "Card Office hands the card over to you"), never **how the other role does it**.
- A capability a role does **not** have is not documented in its help (do not write "you cannot…" lists that reveal the other role's features).
- Each help file is **self-contained**: no links to other documents, no references like "see the processor guide" for a role that cannot read it. (The administrator help may point to the processor guide because administrators see both.)

## 4. How to write

- **Language: English** (the application is English). Plain, short sentences. Address the reader as "you".
- **UI labels exactly as on screen, in bold:** **Submit for approval**, **To approve**, **Save & mark completed**. If a label changes in the code, change it everywhere in `docs/`.
- Task-oriented in help ("Request a card", "Decide a request"): numbered steps, what to click, what happens next. Tables for fields, statuses, rules.
- Business documents are complete and precise: numbers (limits, 20 MB, 4 accounts, 10 days), mandatory fields, rules, who is notified, what the history records.
- State **what exists today**. Anything simulated or missing goes to `not-yet-implemented.md`, never into a process as if it worked.
- No code, class names, table names or developer jargon in `docs/`.
- No screenshots yet (the Help renders plain Markdown). Describe screens in words and tables.

## 5. File format (the Help section depends on it)

Standard Markdown, starting with this header:

```
---
title: Approving card requests
audience: approver          # requester | approver | processor | administrator | business
order: 2                    # help files only: order in the Help menu
reviewed: 2026-10-09        # date you last checked the file against the application
---
```

- `audience: business` for everything in `docs/business/` and `docs/README.md`.
- Headings: one `#` title, topics as `##`, sub-topics `###`. Tables, lists, bold and links to documents of the **same audience** only.
- Set `reviewed` to today whenever you touch or re-verify a file.

## 6. Procedure

0. **Catch-up first (section 6c):** run `scripts\Check-DocumentationDrift.ps1`. If earlier changes were left undocumented, include them in this round.
1. **List what changed for the user** (from the diff and the request): new/changed/removed behaviour, labels, rules.
2. **Find the documents** with the table in section 2. Search `docs/` for the old labels and numbers (`grep` the label you changed).
3. **Update `docs/business/`** first, completely.
4. **Update the `docs/help/` file of each audience that is affected** — only with what that audience can do or sees.
5. **Update `not-yet-implemented.md`** (remove what is done, add what is simulated).
6. **Update the developer side** when roles/permissions or architecture changed (`PERMISSIONS.md`, `AI/*`, `CLAUDE.md`).
7. **Interactive guide and screenshots** (section 6b): update the screenshot catalogue, mark affected guide steps stale, and create a screenshot task when screenshots must be supplied.
8. **Set `reviewed:`** in every file you touched.
9. **Run the tests:** `dotnet test tests/Cardex.Application.Tests --filter DocumentationTests`. They fail when a status, request type, role, phase or lane of the application is missing from the documentation, when a header is invalid, or when a help file mentions another audience's capability. Fix the documentation (or, for a new capability, extend the test's lists) — never silence a test to get through.
10. **Say it clearly in your answer:** which documents you updated and — in a separate, visible sentence — **whether the team has to deliver screenshots** (name the task file).

## 6b. The interactive guide and screenshot tasks

The planned **interactive guide** ([`docs/interactive-guide/PLAN.md`](../../docs/interactive-guide/PLAN.md)) shows real screenshots. **You can neither take nor invent screenshots** — only the team can. So every change that affects a screen must leave a visible trace that tells the team what to supply.

**Step 1 — keep the catalogue right (always).** The shot list in `PLAN.md`, section 5, is the catalogue of all screens the guide shows. For every screen the change adds, changes or removes, add, edit or delete its row (ID, role/user, state, how to reach it, what must be visible, priority). Keep IDs stable; use the next free number for a new screen and never reuse a retired ID.

**Step 2 — decide whether a task is needed.** Create a task when, because of the change, **a screenshot must be taken or re-taken now**:

| Situation | Task? |
|-----------|-------|
| The guide does not exist yet and no screenshot of the affected screen exists in `docs/interactive-guide/screenshots/` | **No** — the catalogue row is enough; it will be requested when the guide is built |
| A screenshot of the affected screen already exists and the screen changed visibly (layout, labels, buttons, colours, new elements) | **Yes** — it is now outdated |
| The guide exists (`guide.json`) and a new or changed screen/step needs a picture | **Yes** |
| The change is invisible on the screens (a rule, a notification, a number in text) | **No** — documentation only |

**Step 3 — create the task.** Copy [`docs/interactive-guide/tasks/TEMPLATE.md`](../../docs/interactive-guide/tasks/TEMPLATE.md) to `docs/interactive-guide/tasks/Task-create-new-screenshots-<YYYYMMDD>-<slug>.md` (`<slug>` = the feature in a few lowercase words). Fill in the header (`status: open`, `created` and `reviewed`: today), explain in business language why, and list **every screenshot** with ID, role/user, state, how to reach it, what must be visible, the exact file path to create and what it replaces. Then add a row to the table *Open tasks* in `docs/interactive-guide/tasks/README.md` (remove the *none* row). One task per change; if an open task for the same screens exists, extend it instead of creating another.

**Step 4 — if `guide.json` exists,** update it as far as it can be done without the new picture:
- change the `title`/`text` of the affected steps from the updated `docs/help/<audience>.md`;
- set `"stale": true` on every step whose screenshot is outdated or missing (the page shows a notice "this screen has changed — picture being updated"); the task must name these step ids;
- remove steps and flows of functionality that no longer exists, and delete their screenshots;
- never move or resize hotspots on a screenshot you have not seen.

**Step 5 — tell the user.** In the final answer, in its own sentence: *"The team has to deliver N new screenshots — see `docs/interactive-guide/tasks/<file>`."* Never bury it. If no task was needed, say "no new screenshots needed".

**When the screenshots arrive** (the user says they are in): check the files exist, update `guide.json` (propose hotspots and texts from the picture and the help text, let the owner review), remove the `stale` marks, set the task to `status: done`, move it to `docs/interactive-guide/tasks/done/` and update the table in `tasks/README.md`.

`DocumentationTests` checks the task files (valid header, listed while open) and, once `guide.json` exists, that its screenshots exist and that every stale step is covered by an open task.

## 6c. Catch-up — when documentation was forgotten in an earlier change

Documentation is checked **in retrospect**, not by blocking a commit. The point to which `docs/` is known to match the application is recorded in [`docs/documentation-sync.md`](../../docs/documentation-sync.md) (`Last synchronised commit: <hash>` or `none`).

**When to run it:** at the start of any task that changes user-visible behaviour, whenever the user asks "is the documentation up to date?", at `/feature-done`, and always before a release.

**How:**

1. Run `powershell -ExecutionPolicy Bypass -File scripts\Check-DocumentationDrift.ps1`. It lists, grouped by area, the committed and uncommitted changes since the recorded commit in the folders that carry behaviour (screens, rules, domain, integrations, database) and which documents they may affect. It only informs; it never fails.
2. For every listed area decide whether the change was **user-visible** (a screen, label, status, rule, role, notification, number). Read the real diff (`git log -p <hash>..HEAD -- <path>` or the current code), not just file names. Pure refactoring needs nothing.
3. Bring `docs/business/`, the affected `docs/help/<audience>.md`, the screenshot catalogue and — where a picture is outdated — a screenshot task (section 6b) up to date for **all** of it, in one go, together with the change you are currently making.
4. Record the new point: set `Last synchronised commit` in `docs/documentation-sync.md` to the current commit (`git rev-parse --short HEAD`; before the first commit leave `none`), set the date and `reviewed:`.
5. In your answer say that you caught up (and which earlier changes were missing from the documentation).

A suggested commit message for a pure catch-up: `docs: catch up documentation with <what>`.

**Limits of the check:** the script sees *which* behaviour-carrying files changed, not whether the change mattered. The judgement in step 2 is yours. `DocumentationTests` additionally catch the mechanical gaps (a new status, request type, role, phase or lane that no document mentions).

## 7. Checklist (definition of done for documentation)

- [ ] Every user-visible change is described in `docs/business/`.
- [ ] Each affected role's `docs/help/` file is updated, and only with its own capabilities.
- [ ] No other audience's capability leaked into a help file.
- [ ] UI labels in the documentation match the screen exactly.
- [ ] `not-yet-implemented.md` is up to date.
- [ ] The screenshot catalogue (`docs/interactive-guide/PLAN.md`, section 5) lists every changed, new or removed screen.
- [ ] If a screenshot must be supplied, a task file exists and is listed in `docs/interactive-guide/tasks/README.md`, and the user was told.
- [ ] Earlier undocumented changes were caught up (section 6c) and `docs/documentation-sync.md` points to the current commit.
- [ ] `reviewed:` is today's date in every touched file.
- [ ] `DocumentationTests` pass.

## 8. Why this matters for the Help section

The in-app Help (a later task) will be rendered directly from `docs/help/*.md` according to the `audience` header and the person's role and functions. Stale or mixed-up documentation would show a user wrong or foreign instructions. Keep each file correct, scoped to its audience and in the format above.
