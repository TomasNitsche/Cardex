---
title: Process — changing a card, blocking it, new card after a block
audience: business
reviewed: 2026-11-26
---

# Process — change, block, new card after a block

These requests refer to an **issued card** (a completed request of type *New card* or *New card after block*). They use the same approval route as a new card: approver (skipped with **No approver is needed**), e-commerce approver when e-commerce is (still) requested, then Card Office, who checks the request and sends it to the bank (**Send to bank**).

## Request types

| Type | Label in the application | Started from |
|------|--------------------------|--------------|
| New card | **New card** | **New request** |
| Change of a card | **Change** | **Change / block** on a card |
| New card after a block | **New card after block** | **New card after block** on a blocked card, or prepared automatically (see below) |

## Change / block

The requester opens a card and chooses **Change / block**. The form is the new-request form **prefilled with the current values of the card**. **Company and card type cannot be changed.**

**Actions**
- **Block the card.**
- **Prepare a request for a new card after the block** (only together with the block).
- **Reset the internet banking password.**

**Data that can be changed:** first and last name, e-mail, mobile, job position, main account and assigned accounts (an account is removed by clearing it), approver data (or **No approver is needed**), weekly limits, e-commerce on/off and its approver.

**Limits**
- When a limit differs from the card, the requester must say whether the change is **Permanent** or **Temporary (from – to)**.
- A temporary change needs both dates; the end cannot be before the start or in the past.
- While the request is being filled in, a table **Your changes** shows *original → requested* for every field that differs.

**Rules**
- Something must change: a value, a block or a password reset.
- A card can have only **one open change** at a time.
- A **blocked card cannot be changed**.
- A requester can change only their own cards: cards they requested, or cards that name them as the holder. An assistant can also change and block the cards they requested for other people.
- Approval restarts when a submitted change is edited, as with a new card.

## What the processor does and what happens to the card

After Card Office has sent the change to the bank, they complete the **Sent to bank** change with **Save & mark completed** (no card number or handover date is needed). Completing it updates the register:

| Part of the change | Effect on the card |
|--------------------|--------------------|
| Name, e-mail, mobile, position, accounts, approver, e-commerce | The card takes the new values |
| Limits, **permanent** | The card takes the new limits |
| Limits, **temporary** | The card keeps its standing limits; the temporary limit and its dates are recorded in the history of the card |
| **Block** | The card is **blocked**, the block date is recorded |
| Password reset | Recorded in the history of the card |

The history of the card names every change with the values *old → new*. A completed change itself shows only that it was applied; the details are in the history of the card.

## New card after a block

- On a **blocked** card the requester (or the processor) can choose **New card after block**. The form is prefilled with the data of the blocked card.
- If the block was requested with **Prepare a request for a new card after the block**, then **when the block is completed** the application prepares this request (status **New request**) for the requester and notifies them. The requester checks it and submits it.
- The form reminds that **within 10 days after the block no new documents are required**.
- A blocked card can have **only one** request for a new card (a rejected one does not count).
- Once completed by the processor (new last 4 digits and handover date), the new card is a card like any other.

## What the requester sees

A card tile shows **Change / block** while the card is active, or **New card after block** when it is blocked and no new-card request exists. A blocked card is marked **Blocked** with the block date. Open and completed changes appear as their own tiles with their road of progress.
