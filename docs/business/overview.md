---
title: CARDEX — overview
audience: business
reviewed: 2026-11-26
---

# CARDEX — overview

## Purpose

CARDEX is the **register of corporate payment cards** issued to employees of the hockey clubs, and the **web workflow for requesting them**. It replaces requests that travelled by e-mail and Excel. Every request, every decision and every change of a card is recorded, so the history of each card can be traced.

## Who uses it

| Who | What they do in CARDEX |
|-----|-------------------------|
| **Requester** — any employee of a club | Requests a card for themselves, follows the request, later changes or blocks the card |
| **Assistant** — a requester with this function, assigned by an administrator | Requests cards for other people (e.g. the managers they work for) and follows those requests |
| **Approver** — named on the request by the requester (usually the supervisor) | Approves, returns or rejects the requests that name them |
| **E-commerce approver** — the "head" approver | Gives the second approval when the card is requested with e-commerce |
| **Processor** — Card Office, one or more people | Sees all requests and cards, records issued cards, completes requests |
| **Administrator** | Manages who may use the application and in which role |

Details: [roles.md](roles.md).

## The big picture

```
Requester ──►  Approver  ──► (E-commerce approver) ──► Card Office check ──► Bank ──► Card issued
 submits        approves        only if e-commerce       checks, sends   issues   the processor records
                                is requested             to the bank     the card the issued card
```

1. The requester (or an assistant for them) fills in a short form (company and account, personal data, approver, card type and limits, attachments) and submits it.
2. The approver named on the request approves — usually the supervisor, but the requester may name anybody and answers for the choice; when the holder has nobody above them (e.g. a board member), the requester ticks **No approver is needed** and this step is skipped. If e-commerce was requested, the e-commerce approver approves as well.
3. After the last approval (or right after submission when no approval is needed) the request goes to **Card Office**, not to the bank. Card Office checks it and only then **sends the request with its attachments to the bank** (**Send to bank**), with Card Office in copy. Nothing ever goes to the bank automatically.
4. The bank sends paper documents for signing (Card Office can mark the request **Waiting for signature**); after the signature it issues the card. Card Office hands it over and **records the issued card** (last 4 digits, validity, handover date) in CARDEX. The request is then complete and the card is part of the register.
5. Later the holder can ask for a **change** (data, accounts, limits, e-commerce), a **block** or a **new card after a block**. These follow the same approval route.

Details: [process-new-card.md](process-new-card.md) and [process-change-and-block.md](process-change-and-block.md).

## Principles

- **A user sees only what concerns them.** A requester sees their own cards and requests (an assistant also those they filed for others; a card holder also those filed for them). An approver or e-commerce approver also sees the requests they have to decide. Only processors and administrators see everything.
- **Nobody approves their own card.** The approver and the e-commerce approver cannot be the card holder.
- **The requester always knows where the request is** and what happens next (the road of the request, see [statuses.md](statuses.md)).
- **Only the last 4 digits of a card number are ever stored or shown.**
- **Everything is recorded.** Submissions, edits, decisions, documents, mails and changes of the register are written to a history that is shown on the request.
- **The language of the application is English.**

## Glossary

| Term | Meaning |
|------|---------|
| **Request** | One submission: a new card, a change of a card, or a new card after a block |
| **Card** | A completed request of type *New card* or *New card after block*; its record in the register |
| **Approver** | The person named on the request who approves it first (usually the direct manager); none with **No approver is needed** |
| **Assistant** | A user who may request cards for other people |
| **E-commerce approver** (head approver) | The person who approves the use of the card for e-commerce; same person for all companies except one |
| **Processor** | Card Office; keeps the register and completes requests |
| **Card Office** | The department that processes the requests and receives the copy of the mail to the bank |
| **Weekly limit** | Limit of the card per week: *cash*, *non-cash* and *total* |
| **Card type** | *MC embossed* or *MC Gold*; each has a maximum total weekly limit |
| **Block** | The card is blocked at the bank and recorded as blocked in the register |
| **Road of the request** | The row of bubbles showing the phases of a request |
