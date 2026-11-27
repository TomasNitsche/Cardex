---
title: Signing in and who may use the application
audience: business
reviewed: 2026-11-26
---

# Signing in and who may use the application

Everybody who requests, approves or processes cards signs in. There are no passwords and no accounts that somebody has to prepare in advance: a person proves that the e-mail address is theirs with a **one-time code**, and the application recognises them by that address.

## How a person signs in

1. They open CARDEX and, when they are not signed in, land on **Sign in**.
2. They enter their e-mail address and click **Send me a code** — or, where it is switched on, click **Sign in with Microsoft** (see below).
3. A 6-digit code arrives by e-mail (the subject is *CARDEX sign-in code*).
4. They enter the code and click **Sign in**. They arrive where they wanted to go — for example the request an approver was e-mailed about.

**Sign out** is in the top bar. A sign-in lasts **8 hours** and is extended while the person keeps working; after that they sign in again.

## Signing in with the company Microsoft account

People of the company can sign in without a code: **Sign in with Microsoft** on the sign-in page takes them to the company's Microsoft sign-in (single sign-on, so a person who is already signed in to Microsoft in the browser is let through without typing anything) and back.

- **Who is accepted:** members of the company's own Microsoft tenant. Guests of that tenant and accounts of other organisations are refused. The Microsoft account must carry an **e-mail address**; without one the person uses an e-mail code.
- **The same account:** the first time, the e-mail address of the Microsoft account finds the person's account — by the e-mail address, or by the user name, which is the address for accounts made at a first sign-in even if an administrator changed the e-mail since — or creates a **Requester** one when the domain is allowed. From then on the person is recognised by the permanent identity of the Microsoft account, **not** by the address, so a changed address does not create a second account and nobody can take over an account by presenting its address. The same account is used whether the person comes by Microsoft or by a code.
- **The usual rules:** the domain must be allowed (or the person already has an account), a deactivated user is refused. An account that is already bound to one Microsoft account is never given to another one; if the binding is wrong (for example IT created the person's Microsoft account again), an administrator unlinks it in the user's form (see [administration.md](administration.md)).
- **First administrators:** an address named as a first administrator is not created through Microsoft — that person signs in once with an e-mail code, which proves the mailbox; after that Microsoft works for them too.
- Once a browser has signed in with Microsoft, the sign-in page sends it there by itself next time. Right after **Sign out**, and when the person chooses to use a code, it does not.
- If Microsoft sign-in does not work for an account (a guest, no e-mail address, not allowed, a failure), the page says so with one message and the person can use an e-mail code instead.
- It is switched on only when IT has registered the application with Microsoft and the application has been told the company's tenant (see [not-yet-implemented.md](not-yet-implemented.md)); until then the page offers the e-mail code only.

## Who may sign in

| Who | Condition |
|-----|-----------|
| **Anybody from an allowed company** | The domain of their e-mail address (the part after the @) is on the list of allowed domains and is active. An administrator keeps the list (see [administration.md](administration.md)) — one entry per company that may request cards |
| **A person an administrator added** | May sign in with their address whatever the domain is, until deactivated |
| **The first administrators** | Addresses named in the application's settings may always sign in and are created as **Administrator** — this is how the very first administrator exists |
| **Nobody else** | The application sends no code and says nothing that would reveal which addresses are allowed |

A **deactivated** user cannot sign in even if the domain is allowed.

## The first sign-in creates the account

When a person from an allowed domain signs in for the first time, an account with the role **Requester** is created automatically; their name is made from the address (jan.novak@… becomes *Jan Novak*). Nobody has to be added. More rights — Processor, Administrator, the e-commerce approver function — are assigned by an administrator (see [roles.md](roles.md)). The same person has the same account whichever way they sign in.

## The code

- Valid for **10 minutes**, usable **once**; a new code replaces the older one.
- At most **5 attempts** per code; after that a new code is needed.
- At most **5 codes per address in 15 minutes** (and a limit per computer); then the person is asked to wait. The limit is the same for every address, allowed or not.
- The wording on the screen is the same whether or not the address is allowed: *"If your company may use Cardex, we send you a code"*. A wrong or expired code is reported with one message that does not say which it was.
- The code is never put into the subject, never written to the application log, and only a protected form of it is stored.

## Approvers must be able to sign in

An approver or e-commerce approver named on a request decides by signing in. So a request **cannot be saved or submitted while the approver's (or, with e-commerce, the e-commerce approver's) e-mail domain is not allowed** (the same holds for the card holder when an assistant requests a card for somebody else) — the form says so, and the requester asks an administrator to add the company's domain. The mail that tells an approver about a waiting request contains a link to the request; after signing in the person lands on it.

## History

Sign-in codes sent, signing in, failed attempts, refusals of deactivated users and the automatic creation of accounts are recorded in the history, together with every change of the list of allowed domains.

## Development

In the development environment the application can run without sign-in, with a user switcher in the top bar; that mode cannot be switched on anywhere else.
