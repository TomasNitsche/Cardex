---
title: Template — Task-create-new-screenshots
audience: business
reviewed: 2026-10-09
---

# Template — create new screenshots

> Copy this file to `Task-create-new-screenshots-<YYYYMMDD>-<slug>.md`, replace the header below and every `<…>` and delete this paragraph. The header of a real task has these keys:
>
> ```
> ---
> title: Screenshots — <short name of the change>
> audience: business
> reviewed: <today>
> status: open                 # open | delivered | done
> created: <today>
> ---
> ```

# Screenshots — `<short name of the change>`

**Status:** open · **Created:** `<date>` · **Requested by:** the documentation upkeep after `<feature / change>`

## Why new screenshots are needed

`<One or two sentences in business language: what changed on which screen, and why the existing screenshot is wrong or missing.>`

Changed behaviour is documented in: `<links to the updated docs/business and docs/help files>`.

## Screenshots to deliver

| ID | Role / user | Screen / state | How to reach it | Must be visible | File to create | Replaces |
|----|-------------|----------------|-----------------|-----------------|----------------|----------|
| `<R03>` | `<requester / jana.cista>` | `<screen and state>` | `<steps>` | `<what must be on the picture>` | `docs/interactive-guide/screenshots/<role>/<ID>-<slug>.png` | `<existing file or "new">` |

Guide steps affected (marked `stale` in `guide.json` until delivered): `<step ids>`

## How to take them

Follow [`../PLAN.md`](../PLAN.md), section 5: 1440 px wide, 100 % zoom, PNG, English UI, sample data only, taken as the user named above, without the DEV switcher in the picture. Use the same window size as the other screenshots so the hotspots line up.

## After delivery (for the assistant or developer)

1. Check that every file in the table exists in `docs/interactive-guide/screenshots/`.
2. Update `guide.json` for the affected steps: propose hotspots and texts from the screenshot and `docs/help/<audience>.md`, remove `"stale": true`, and have the owner review the positions.
3. Set this task's `status` to `done`, move it to `docs/interactive-guide/tasks/done/`, update the table in [`README.md`](README.md).
