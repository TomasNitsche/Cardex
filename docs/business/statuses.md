---
title: Statuses, the road of a request, colours and notifications
audience: business
reviewed: 2026-11-26
---

# Statuses, the road of a request, colours and notifications

## Statuses of a request

| Status | Meaning | Whose turn | Can the requester edit? |
|--------|---------|------------|:----------------------:|
| **New request** | Saved, not yet sent to anybody | Requester | yes |
| **Returned for completion** | An approver sent it back with a note | Requester (edit and submit again) | yes |
| **Awaiting approver** | Submitted; the approver named on the request has to decide | Approver | yes — restarts the approval |
| **Awaiting head approval** | The approver approved (or none is needed); the e-commerce approver has to decide (e-commerce only) | E-commerce approver | yes — restarts the approval |
| **Approved** | All approvals given (or none needed); waits for Card Office to check it and send it to the bank — **nothing has been sent to the bank yet** | Processor (Card Office) | yes — restarts the approval |
| **Sent to bank** | Card Office checked it and sent it to the bank (**Send to bank**, or **Mark as sent by hand** when Card Office sent it outside the application) | Bank, then Card Office | no |
| **Waiting for signature** | Sent to bank; the bank's paper documents have arrived and wait for the card holder's signature. Set by the processor by hand | Processor (Card Office) arranges the signing | no |
| **Rejected** | An approver rejected it; final | nobody | no |
| **Completed** | The processor completed it: the card is issued and handed over, or the change is carried out | nobody | no |

In the processor's grid an **Approved** request is called **To process**, because it is the processor's turn: they check it and send it to the bank. A request submitted with **No approver is needed** skips **Awaiting approver**, but never skips Card Office.

Request types: **New card**, **Change**, **New card after block**.

## The road of a request

On the detail of a request and at the top of its edit form a row of bubbles shows the phases and where the request is. The sentence under the bubbles says in plain words what happens next.

| Phase (bubble) | Present when | Done when |
|----------------|--------------|-----------|
| **Submitted** | always | the request was submitted |
| **Approver** | unless **No approver is needed** was ticked | the approver approved (name and date are shown) |
| **E-commerce approval** | only when e-commerce is requested | the e-commerce approver approved |
| **Card Office check** | always | Card Office checked the request and sent it to the bank (name and date are shown) |
| **Bank** | always | the processor completed the request (it is the current phase while the request is sent to bank or waiting for signature) |
| **Card issued** | new card or new card after block | the processor completed it |
| **Change done** | change | the processor completed it |

- Done phases are blue with a check mark, the current one is bronze, the following ones are grey, and a rejected phase is red with a cross.
- If a submitted request is edited, the approval starts again and the earlier approvals are not shown as done.
- Tiles on the start page show the same "what happens next" sentence.

| Status | What happens next (sentence shown to the user) |
|--------|-----------------------------------------------|
| New request | Not submitted yet — submit it for approval when ready |
| Returned for completion | Returned for completion, with the note — edit and submit again |
| Awaiting approver | Waiting for the approver (name) to approve |
| Awaiting head approval | Approver approved (or: submitted without an approver); waiting for the e-commerce approval |
| Approved | Approved (or submitted without an approver); Card Office checks the request and sends it to the bank |
| Sent to bank | Sent to the bank; the bank prepares documents for signing, Card Office hands the card over and records it (for a change: confirms it) |
| Waiting for signature | The bank's documents have arrived and wait for the card holder's signature; Card Office arranges the signing |
| Rejected | Rejected, with the note |
| Completed | Done; for a card: the card ending in the last 4 digits was issued and handed over on the date |

## The register (processor's grid) — lanes and colours

| Lane | Contains | Colour | Meaning |
|------|----------|--------|---------|
| **To process** | Approved requests (to check and send to the bank), requests sent to bank and requests waiting for signature | strong orange, bronze bar on the left, solid **To process** badge, "waiting N days" | The processor's turn — always at the top, the longest waiting first |
| **In approval** | New, returned, awaiting approver, awaiting head approval | pale orange | Nothing to do for the processor yet |
| **Issued** | Cards (completed new card / new card after block) | green | In the register |
| **Blocked** | Blocked cards | red | The card is blocked |
| **Closed** | Rejected requests, completed changes | grey | Finished |

Chips above the grid (**To process**, **In approval**, **Issued**, **Blocked**) show the number of rows and filter with one click; **Show all** clears the filter.

The requester's tiles use the same colours at the left edge: green for an issued card, orange for an open request, red for a blocked card, grey for finished requests.

## Notifications

| When | Who is notified | Content |
|------|-----------------|---------|
| A request is submitted, or an edit restarted the approval | Approver (with **No approver is needed**: the e-commerce approver, or nobody when the request is approved at once) | A request awaits your approval |
| The approver approved an e-commerce request | E-commerce approver | A request awaits your approval |
| An approver returns or rejects | The card holder and, when an assistant filed the request, the assistant too | The decision with the note |
| Card Office clicks **Send to bank** (never automatically) | The bank, Card Office in copy | The request with its attachments (for a change: the list of changes, block, password reset) |
| A block with "new card" is completed | Requester | A new-card request is prepared for you |

> Until the real mail connection exists, notifications are written to the application log only; nothing is sent. See [not-yet-implemented.md](not-yet-implemented.md).

## History

Every request shows its **History**: who did what and when — creation, submission, edits (with "approval restarted" where it applies), submission without an approver, decisions with their notes, **Sent to bank** (also *Sending to bank failed* and *sent by Card Office outside the application*), **Waiting for signature**, documents added, downloaded and deleted, mail sent to the bank, completion. A card shows in its own history every change applied to it (old → new), blocks and temporary limits.
