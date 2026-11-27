---
title: Screenshot tasks — what the team has to deliver
audience: business
reviewed: 2026-10-09
---

# Screenshot tasks

When the application changes in a way that makes a screenshot of the [interactive guide](../PLAN.md) **new, missing or outdated**, the documentation skill ([`AI/Skills/documentation-upkeep.md`](../../../AI/Skills/documentation-upkeep.md)) does **not** guess or fake an image. It creates a task file here, named

`Task-create-new-screenshots-<YYYYMMDD>-<slug>.md`

and lists it in the table below. **A task in the table "Open tasks" means somebody has to supply screenshots.**

## Open tasks

| Task | Created | What changed | Screenshots needed |
|------|---------|--------------|-------------------:|
| _none_ | | | |

## How to deliver a task

1. Open the task file. It lists every screenshot: its ID, the user to be, how to reach the screen, what must be visible and the exact file name.
2. Take the screenshots as described in [`../PLAN.md`](../PLAN.md), section 5 (1440 px wide, 100 % zoom, PNG, sample data only, no DEV switcher in the picture).
3. Save them under `docs/interactive-guide/screenshots/<role>/` with the file names from the task (an existing file with the same name is simply replaced).
4. Tell the assistant (or the developer on the task) that the screenshots are in. They then update `guide.json` (hotspots and texts), remove the *stale* marks of the affected steps, set the task's `status` to `done`, move the file to [`done/`](done/) and update this table.

## Statuses of a task

| `status` | Meaning |
|----------|---------|
| `open` | Waiting for the screenshots |
| `delivered` | Screenshots are in the folder, the guide is not updated yet |
| `done` | The guide is updated; the file is moved to `done/` |

## Closed tasks

Closed tasks are kept in [`done/`](done/) as the history of what changed in the application and when.
