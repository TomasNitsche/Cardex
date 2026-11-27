---
title: Roles, approver functions and assistants
audience: business
reviewed: 2026-11-26
---

# Roles, approver functions and assistants

## Roles (assigned by an administrator)

| Role | Who | In short |
|------|-----|----------|
| **Requester** | every employee allowed into the application | Requests and manages their own cards |
| **Processor** | Card Office, one or more people | Sees all requests and cards, records issued cards, completes requests |
| **Administrator** | application administrators | Everything a processor does, plus managing users and roles |

Everybody whose e-mail domain is on the list of allowed domains is a Requester automatically from their first sign-in (see [sign-in.md](sign-in.md)); other people are added by an administrator. Everybody who can enter the application is at least a Requester. A processor or administrator can also request a card for themselves.

## Approver functions (not assigned — they follow from the requests)

**Approver** and **E-commerce approver** are *not* roles. Nobody assigns them. A person has the function when requests name them:

- The **approver** is named on the request by the requester. When the company directory knows the requester's supervisor, the form proposes them, but the requester may name anybody else — in some companies the structure is not known. The requester answers for the choice. A request can also be submitted with **No approver is needed** (the card holder has nobody above them, e.g. a member of the board); it then has no approver, and Card Office checks the declaration.
- The **e-commerce approver** is named on the request when e-commerce is requested. The same person acts for all companies except one company that has a different one. Also filled in from the directory. Where the directory names nobody, an administrator can assign the **e-commerce approver** function to a user (*Administration → Users & roles*); that person is then proposed on such requests.

A person with an approver function is still a Requester and can request cards. The top bar shows the role and the functions, for example *Requester · Approver*.

## Assistant (a function assigned by an administrator)

In some companies an **assistant** files the card requests for several people (for example for 5–6 managers who do not use the application themselves). An administrator gives a user the **Assistant** function in *Administration → Users & roles*. It is a function on top of the role, not a role.

- An assistant may request cards — new card, change, block, new card after a block — **for anybody from an allowed company**, not only for themselves; they enter the card holder's e-mail.
- An assistant sees the requests and cards they filed next to their own (several tiles on **My cards & requests**) and edits them like their own — **as long as they have the function**. When an administrator removes it, the person is a plain requester again and sees only the cards that name them as the holder; the requests they filed for others stay with the card holders and Card Office. (Deactivating the account stops all access.)
- The card holder does not have to use the application. If they sign in with the e-mail written on the request, they see that request and card as their own, too.
- The top bar shows the function, e.g. *Requester · Assistant*.

## What each person can do

| Capability | Requester | Assistant | Approver / E-commerce approver (named on the request) | Processor | Administrator |
|------------|:---------:|:---------:|:-----------------------------------------------:|:---------:|:-------------:|
| Request a new card, a change/block of own card, a new card after a block | yes | yes | yes (as requester) | yes | yes |
| Request cards (new, change, block) for other people | — | **yes** | — | yes | yes |
| See own cards and requests (filed by them or naming them as the card holder) | yes | yes, plus those filed for others | yes | yes | yes |
| Edit own request until Card Office sends it to the bank | yes | yes, also those filed for others | yes (own) | yes | yes |
| Add documents to own request while it can be edited | yes | yes | yes (own) | yes | yes |
| See and decide requests that name them | — | — | **yes**, only at their step | — | — |
| See all cards and requests | — | — | — | yes | yes |
| Check an approved request and send it to the bank; record that the bank's documents wait for signature; enter card data and complete a request | — | — | — | yes | yes |
| Add or delete documents on any request | — | — | — | yes | yes |
| Export the register (the report) | — | — | — | yes | yes |
| Manage users, roles and functions | — | — | — | — | yes |
| Manage the allowed e-mail domains (who may sign in) | — | — | — | — | yes |

## What each person sees in the menu

| Menu entry | Shown to |
|------------|----------|
| **My cards & requests** | every user except processors and administrators |
| **All cards & requests** | processors and administrators (instead of the previous entry) |
| **New request** | everybody |
| **To approve & history** | people who act as approvers: shown as soon as a request has waited for their decision and kept afterwards, so they keep the history of their decisions; the number of waiting requests is shown only while something waits |
| **Administration → Users & roles** | administrators |
| **Administration → Allowed domains** | administrators |
| **Sign out** (top bar) | everybody who signed in |
| **System info** (button at the bottom of the menu; opens a small menu with the application version and the environment) | everybody |

## Rules

- A request that a person is not allowed to see behaves as if it did not exist — no "forbidden" message that would reveal it.
- An administrator cannot demote or deactivate themselves, and at least one active administrator always remains.
- A deactivated user can no longer do anything in the application.
