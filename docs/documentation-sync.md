---
title: Documentation synchronisation point
audience: business
reviewed: 2026-11-26
---

# Documentation synchronisation point

This file records **up to which commit the documentation in `docs/` is known to match the application**. It is what makes a *catch-up* possible: if a change was committed without updating the documentation, the next change brings the documentation up to date for everything that happened since this point (see [`AI/Skills/documentation-upkeep.md`](../AI/Skills/documentation-upkeep.md), section 6c).

Last synchronised commit: `00a2558`
Synchronised on: 2026-11-26
Note: brought up to date on branch feature/approver-assistant-signature (free approver choice, "No approver is needed", assistant function, Card Office check and Send to bank, the statuses Sent to bank and Waiting for signature) on top of 00a2558; the Microsoft sign-in of 00a2558 was already documented in its own change.

## How it is used

1. Run `powershell -ExecutionPolicy Bypass -File scripts\Check-DocumentationDrift.ps1`. It lists the changes since the commit above that may have changed user-visible behaviour and which documents they may affect.
2. Review those changes against `docs/` and update what is out of date — together with whatever else you are changing.
3. Replace the commit hash above with the **current commit** (`git rev-parse --short HEAD`) and the date, and set `reviewed:` in this file.

Being behind is not an error: a forgotten update is simply caught up in the next one. The only rule is not to leave it behind for good.
