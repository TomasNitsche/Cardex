---
title: Process — requesting a new card
audience: business
reviewed: 2026-11-26
---

# Process — requesting a new card

## Steps

| # | Who | What happens | Result |
|---|-----|--------------|--------|
| 1 | Requester (the card holder, or an assistant for them) | Opens **New request** (or **Request a card** when there is nothing yet), fills in or checks the form, attaches documents and chooses **Save** or **Submit for approval** | Status **New request** (saved) or **Awaiting approver** (submitted). Submitted with **No approver is needed**: straight to step 3 or 4 (never to the bank) |
| 2 | Approver | Gets a notification and finds the request under **To approve & history**. Approves, returns it for completion or rejects it | **Awaiting head approval** (e-commerce only), **Approved**, **Returned for completion** or **Rejected** |
| 3 | E-commerce approver | Only when e-commerce was requested: decides the same way after the approver | **Approved**, **Returned for completion** or **Rejected** |
| 4 | Processor (Card Office) | The approved request waits in **To process**. Card Office checks it — for a request without an approver also the requester's declaration — and clicks **Send to bank**: the application mails the request with its attachments to the bank, Card Office in copy. **Nothing goes to the bank before this step.** If something is wrong, Card Office clears it with the requester first | Status **Approved** until sent, then **Sent to bank** |
| 5 | Bank | Prepares the paper documents for signing (for the card holder and the company) and sends them by post. Only after they are signed does the bank produce the card | — |
| 6 | Processor (Card Office) | When the bank's documents arrive, records it with **Documents arrived — waiting for signature** and arranges the signing; keeps the company's copy as a document of the request | Status **Waiting for signature** |
| 7 | Processor (Card Office) | When the card is issued and handed over, records the last 4 digits, validity, handover date and signatures, and marks the request completed | Status **Completed** — the card is in the register |

Step 6 is optional: the processor can complete a request that is **Sent to bank** directly. Nothing about the bank's paperwork is automatic — the bank still works on paper.

If the mail to the bank fails, the request stays **Approved**, the **History** shows *Sending to bank failed* and the processor is told so. Card Office then sends the request to the bank themselves and clicks **Mark as sent by hand** (recorded as *Sent to bank — sent by Card Office outside the application*).

## Who requests the card

- Normally the **card holder** requests the card for themselves. The form is prefilled with their own data from the company directory.
- An **assistant** (a function an administrator assigns, see [roles.md](roles.md)) requests cards for other people, typically for the managers they work for. In the form they choose **The card is for**: **Someone else** (the default; the holder and approver fields start empty) or **Myself** (prefilled with their own data). The card holder must have an e-mail address from an allowed company (see [sign-in.md](sign-in.md)).
- A requester without the assistant function can request a card only for themselves: the card holder's e-mail must be their own.
- The card holder sees the request and the card too, if they ever sign in with the e-mail address written on the request — even though the assistant filed it. Both can edit it, request a change or a block of the card. The detail of such a request shows **Filed by** with the assistant's name.

## The form

Mandatory fields are marked with a red star.

**A) Company**
- **Company** — from the company codebook.
- **Main account** — only card accounts of the chosen company are offered; the currency is shown with the account.
- **Assigned accounts** — optionally up to **4** more accounts.

**B) Card holder**
- **The card is for** (assistants only) — **Someone else** or **Myself**.
- First name, last name, e-mail, mobile, job position. For a card for oneself they are prefilled from the directory.
- **Approver** (name, e-mail, phone) — the person who approves the card. When the directory knows the requester's supervisor, they are **prefilled but can be changed**: anybody may be named, because in some companies the structure is not known. The requester answers for the choice; naming somebody who is not entitled to approve is the requester's responsibility.
- **No approver is needed — the card holder has nobody above them (e.g. a member of the board)** — tick when nobody approves the card. The approver fields disappear and the request skips the approver. The requester answers for this declaration; Card Office checks it when processing the request.

**C) Payment card**
- **Card type**: *MC embossed* or *MC Gold*. Choosing a type fills in the default limits.
- **Weekly limits**: cash, non-cash, total.
- **E-commerce**: tick to enable. The **e-commerce approver** is then filled in (locked when known from the directory) and the request needs an extra approval.

| Card type | Maximum total weekly limit | Default cash | Default non-cash | Default total |
|-----------|---------------------------:|-------------:|-----------------:|--------------:|
| MC embossed | 200,000 | 20,000 | 180,000 | 200,000 |
| MC Gold | 500,000 | 50,000 | 450,000 | 500,000 |

**D) Attachments**
- Czech citizen, or a citizen of a country whose ID shows the residence address: colour scan of the ID card, **both sides**.
- Foreign citizen: scan of the passport plus a document showing the holder's name and residence address.
- PDF, JPG, PNG or TIFF, up to **20 MB** each. Optional in the system; the business asks for them.

## Validation rules

- All mandatory fields are filled; e-mail addresses are valid. The approver's name, e-mail and phone are mandatory unless **No approver is needed** is ticked.
- At most 4 assigned accounts.
- Weekly limits are positive; the **total cannot exceed cash + non-cash**, and cannot exceed the **maximum of the card type**.
- With e-commerce, an e-commerce approver e-mail is required.
- The approver and, with e-commerce, the e-commerce approver must have an e-mail address from an allowed company domain (see [sign-in.md](sign-in.md)) — otherwise they could not sign in to decide, and the request cannot be saved.
- The card holder must be the requester themselves, unless the requester is an assistant; a card holder named by an assistant must have an e-mail address from an allowed company domain.
- **Nobody approves their own card:** the approver and the e-commerce approver must not be the card holder, and whoever files the request (also an assistant) cannot name themselves as approver or e-commerce approver.

## Save, submit, edit

- **Save** keeps the request as **New request** — it is not sent to anybody yet.
- **Submit for approval** sends it to the approver; with **No approver is needed** it goes to the e-commerce approver, or, without e-commerce, straight to Card Office (status **Approved**) — never directly to the bank.
- The requester can **edit the request until Card Office sends it to the bank** (also while it is being approved or approved) and can add or remove documents meanwhile. Once it is **Sent to bank** (or **Waiting for signature**, **Completed**, **Rejected**) it can no longer be edited; a change of the issued card is a change request.
- **Editing a request that was already submitted restarts the approval**: it goes back to the approver, who is notified again, and earlier approvals no longer count (without an approver it goes the same way as at submission — back to Card Office, not to the bank). A request that is only saved, or was returned for completion, stays as it is until it is submitted.
- If something fails while attachments are uploaded, the request itself is kept and the user is told to add the file again — no duplicate request is created.

## Decisions of the approvers

| Decision | Effect | Note |
|----------|--------|------|
| **Approve** | Moves to the next approver, or to **Approved** after the last one | optional |
| **Return for completion** | Back to the requester (**Returned for completion**); the requester edits and submits again | **required** — shown to the requester; the card holder and the person who filed the request are notified |
| **Reject** | The request ends as **Rejected**. A rejected request is final: the requester files a new one if needed | **required** — shown to the requester; the card holder and the person who filed the request are notified |

## Completion by the processor

The processor opens the request in **To process**, sends it to the bank after checking it, and later fills in the processing panel. A request submitted without an approver carries a notice in the panel so that the processor checks the declaration before sending it.

| Field | Mandatory to complete |
|-------|:---------------------:|
| Card number — **last 4 digits only** | yes |
| Handover date | yes |
| Card valid to | no |
| Salary-deduction agreement signed | no |
| Signed by card holder | no |
| Note, documents | no |

- **Send to bank** (only on an **Approved** request) mails the request with its attachments to the bank, Card Office in copy, and moves it to **Sent to bank**. **Mark as sent by hand** (also on an **Approved** request) records that Card Office sent the request to the bank themselves — after a failed mail, or because the mail service cannot carry the attachments yet — without mailing the bank again. If two people click **Send to bank** at the same moment, only one mail goes out; the other is told the request was already sent.
- **Documents arrived — waiting for signature** (only on a **Sent to bank** new card) moves it to **Waiting for signature**; the history records it.
- **Save & mark completed** is possible only for a **Sent to bank** or **Waiting for signature** request. **Save** stores the data without completing.
- After completion the requester can no longer edit the request; the processor can still correct the data and add documents.

## Documents

Requester and processor can both add documents (the requester while the request can still be edited). The processor can add documents to any request that was not rejected, also after completion — for example the salary-deduction agreement, amendments or the company's copy of the bank documents. Approvers can open the documents of the requests they decide. Everyone who opens a document leaves a trace in the history.
