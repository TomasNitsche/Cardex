---
title: Keeping the register of cards (Card Office)
audience: processor
order: 4
reviewed: 2026-11-26
---

# Keeping the register of cards (Card Office)

As a processor you see **all** requests and cards in one register, you record the cards that were issued and you complete the requests. You can also request a card for yourself like any user.

## The register — **All cards & requests**

One row per request or card. The colour tells you whose turn it is:

| Lane | Colour | What it is |
|------|--------|------------|
| **To process** | strong orange with a bronze bar, badge **To process**, "waiting N days" | **Approved — your turn**: check and send to the bank (also requests **Sent to bank** and **Waiting for signature**, until you complete them). Always at the top, the longest waiting first |
| **In approval** | pale orange | Still being approved (new, returned, awaiting approver or head approval) — nothing to do yet |
| **Issued** | green | Cards in the register |
| **Blocked** | red | Blocked cards |
| **Closed** | grey | Rejected requests and completed changes |

Above the table the chips **To process**, **In approval**, **Issued**, **Blocked** show how many rows are in each lane. Click a chip to filter; click **Show all** to clear it.

Further filters: the search box (holder, company, request number, last 4 digits), **All statuses** and **All types**.

Click a column heading to sort the grid by it. The grid shows 25 rows per page; use the page numbers below it to move on.

**Export** saves exactly what the grid shows after filtering (all pages, not only the current one) as an Excel file (.xlsx). Dates and the weekly limit are real Excel values, the header row has a filter and stays visible when you scroll, and rows are coloured like the grid (green = issued, orange = open request). This is the report.

## Your daily work

1. Click the chip **To process**.
2. Open the oldest request. Check it, and its documents, in the detail. A request submitted with **No approver is needed** shows a notice: check the declaration too.
3. When everything is in order, click **Send to bank**. Only now is the request mailed to the bank (with you in copy) and its status becomes **Sent to bank**. Nothing is sent to the bank before you do this. If something is wrong, do not send it — clear it with the requester first.
4. When the bank's paper documents arrive for signing, click **Documents arrived — waiting for signature** and arrange the signing; store the company's copy as a document of the request.
5. When the card is issued and handed over, fill in the **Processing** panel (see below) and click **Save & mark completed**.

## Complete a new card (or a new card after block)

The panel **Processing (Card Office)** on a request that is **Sent to bank** or **Waiting for signature**:

| Field | Needed to complete |
|-------|:------------------:|
| **Card number — last 4 digits** (only the last four) | yes |
| **Handover date** | yes |
| **Card valid to** | no |
| **Salary-deduction agreement signed** / **Signed by card holder** | no |
| **Note** | no |

- **Send to bank** (on an **Approved** request) mails the request with its attachments to the bank, you in copy. **Mark as sent by hand** (also on an **Approved** request) records that you sent the request to the bank yourself — for example after a failed mail — without mailing the bank again.
- **Save** stores the data without completing. **Save & mark completed** completes the request; it is available only for **Sent to bank** and **Waiting for signature** requests.
- **Documents arrived — waiting for signature** (on a **Sent to bank** request) records that the bank's documents wait for the holder's signature. The status changes to **Waiting for signature** and the history records it. The requester sees it too.
- A request submitted with **No approver is needed** shows a notice in the panel: the requester declared that the card holder has nobody above them. Check the declaration before you click **Send to bank**.
- When it is completed, the row turns green: the card is in the register, and the requester can no longer edit the request.
- You can still correct the data of a completed card and add documents later.

## Complete a change or a block

A **Change** has no card number or handover date. Check it and click **Send to bank** like for a new card. After the bank has carried it out, open the **Sent to bank** request and click **Save & mark completed**. Then the card in the register is updated:

- data, accounts, approver and e-commerce take the new values;
- limits change only when the change was **permanent**; a **temporary** limit is recorded in the history of the card;
- a **block** marks the card **Blocked** with the date; the row turns red;
- a password reset is recorded in the history;
- if the requester asked for a new card with the block, a request for it is prepared for them automatically.

For a **New card after block**, complete it like a new card.

## Documents

In the detail of a request you can add documents (**Click to add documents**) — also your own, such as the salary-deduction agreement, amendments or the company's copy of the bank documents, at any time, also after completion — and delete them, and open any document with **Download**. Every opening is recorded.

## History

At the bottom of every request: **History** — who did what and when, including your actions, decisions with notes and the mail sent to the bank. The history of a card also lists the changes applied to it.

## What happens before it reaches you

The requester (or an assistant for them) submits, the approver named on the request approves (skipped when the requester ticked **No approver is needed**), and — if e-commerce was asked for — the e-commerce approver approves. After the last approval (or right after submission when no approval is needed) the request turns **To process** in your register with the status **Approved**. **It has not been sent to the bank yet** — you check it and click **Send to bank**, which mails the request with its attachments to the bank, with you (Card Office) in copy.

If the mail could not be sent, you get a message, the request stays **Approved** and its **History** shows **Sending to bank failed** — the bank has not received the request. Send it to the bank yourself, then click **Mark as sent by hand**; the status becomes **Sent to bank**. Nothing is retried automatically.
