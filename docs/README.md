---
title: CARDEX documentation — how it is organised
audience: business
reviewed: 2026-11-26
---

# CARDEX documentation

Two kinds of documentation live here. Both describe **behaviour as the user experiences it**, not code. (Developer documentation is `README.md`, `CLAUDE.md`, `PERMISSIONS.md`, `database/README.md` and `AI/`.)

| Folder | For whom | What it is |
|--------|----------|------------|
| [`business/`](business/) | analysts, product owner, testers, the team | The complete, precise description of the processes, roles, statuses, rules and screens. **The source of truth.** |
| [`help/`](help/) | the application's users, one file per role | Short, task-oriented guides written for exactly one audience. This is the content of the in-app **Help** section. |

## Business documents

| Document | Content |
|----------|---------|
| [`business/overview.md`](business/overview.md) | What CARDEX is for, who uses it, glossary |
| [`business/roles.md`](business/roles.md) | Roles, approver functions and assistants: who does what, who sees what |
| [`business/process-new-card.md`](business/process-new-card.md) | Requesting a new card, from the form to the handed-over card |
| [`business/process-change-and-block.md`](business/process-change-and-block.md) | Changing a card, blocking it, getting a new card after a block |
| [`business/statuses.md`](business/statuses.md) | Statuses, the road of a request (phases), registry colours, who is notified |
| [`business/sign-in.md`](business/sign-in.md) | How people sign in (e-mail code), who may sign in, the first sign-in |
| [`business/administration.md`](business/administration.md) | Managing users, roles and allowed e-mail domains |
| [`business/not-yet-implemented.md`](business/not-yet-implemented.md) | What the business input asks for but the application does not do yet |
| [`documentation-sync.md`](documentation-sync.md) | The commit up to which this documentation is known to match the application — the basis for catching up forgotten updates |

## Planned

| Document | Content |
|----------|---------|
| [`interactive-guide/tasks/README.md`](interactive-guide/tasks/README.md) | **Screenshot tasks** — created by the documentation upkeep whenever a change makes a screenshot new or outdated; the table *Open tasks* shows what the team has to deliver |
| [`interactive-guide/PLAN.md`](interactive-guide/PLAN.md) | Brief for a future **interactive HTML guide with screenshots** (hotspots, flows, per role), including the list of screenshots the owner must supply before work starts. **Not built yet** |

## Help documents (one per audience)

| Document | Audience | Shown in Help to |
|----------|----------|------------------|
| [`help/requester.md`](help/requester.md) | `requester` | every user |
| [`help/assistant.md`](help/assistant.md) | `assistant` | users with the **Assistant** function (they request cards for other people) |
| [`help/approver.md`](help/approver.md) | `approver` | people who are approver or e-commerce approver of at least one request |
| [`help/processor.md`](help/processor.md) | `processor` | processors (Card Office) and administrators |
| [`help/administrator.md`](help/administrator.md) | `administrator` | administrators |

A person sees the help of **every audience that applies to them** and nothing else: a plain requester never reads what a processor can do.

## Rules that keep the documentation correct

1. **A change that a user or the business can notice updates the documentation in the same change where possible; if it was forgotten, the next change catches it up** (see [`documentation-sync.md`](documentation-sync.md)). The procedure is the skill [`AI/Skills/documentation-upkeep.md`](../AI/Skills/documentation-upkeep.md).
2. `business/` is written first and completely; `help/` repeats only what the audience needs, in task form. A fact (a number, a status name, a rule) is changed in both.
3. Every document starts with a small header (`title`, `audience`, `reviewed`). The in-app Help reads `audience` to decide who sees a file.
4. UI labels are written exactly as they appear on screen, in **bold**. The UI is English, so the documentation is English.
5. Automated tests (`DocumentationTests` in `Cardex.Application.Tests`) check that every status, request type, role and phase of the application is documented, that headers are valid and that a help file does not mention things that belong to another audience. A failing test means the documentation is out of date.
