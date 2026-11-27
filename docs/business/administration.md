---
title: Administration — users, roles and allowed domains
audience: business
reviewed: 2026-11-26
---

# Administration — users, roles and allowed domains

Only administrators see **Administration → Users & roles** and **Administration → Allowed domains**.

## The list

All users with name, user name, e-mail, role and status (**Active** / **Inactive**). Inactive users are greyed out. The current administrator is marked **you**.

## Who gets an account automatically

Everybody whose e-mail domain is on the list of allowed domains (see below and [sign-in.md](sign-in.md)) may use the application. The first time such a person signs in by e-mail code, an account with the role **Requester** is created for them automatically — nobody has to add them. Elevated roles are never derived automatically; an administrator assigns them. Whether somebody is an approver follows from the requests that name them (see [roles.md](roles.md)).

Accounts from the company directory are planned (see [not-yet-implemented.md](not-yet-implemented.md)). Until then, people whose company is not on the list are added by hand with **+ Add user**. An account that exists — including a deactivated one — is never replaced by the automatic one.

## Adding a user

**+ Add user** opens a form:

| Field | Rule |
|-------|------|
| User name | Required, no spaces, unique. It is the login name and **cannot be changed later** |
| Name | Required |
| E-mail | Required, valid, unique |
| Role | **Requester**, **Processor** or **Administrator** |
| Status | Active or inactive |
| Functions | **E-commerce approver** and **Assistant (requests cards for other people)** (both optional, see below) |

## Changing a user

**Edit** changes name, e-mail, role, status and functions, and — for a person who signs in with Microsoft — can **unlink the Microsoft account** (below). This is how a person is made a **processor** (give them the role **Processor**) or stopped from using the application (deactivate). Several processors are possible; they all see the same register.

## Unlinking a Microsoft account

A person who signs in with Microsoft is bound to their Microsoft account at the first sign-in (see [sign-in.md](sign-in.md)); from then on the account is recognised by that Microsoft identity. When the form of a bound user is open, **Microsoft sign-in** shows the button **Unlink Microsoft account** (a second click, **Yes, unlink**, confirms). Use it when IT created the person's Microsoft account again (it is a different identity then) or a wrong identity was bound. Nothing else changes: the user keeps role, requests and history, can still sign in with an e-mail code, and the **next sign-in with Microsoft binds the account again**. The action is recorded (*Microsoft account unlinked*).

## Rules

- You cannot remove your own administrator rights or deactivate yourself — ask another administrator.
- At least one active administrator must always remain.
- A deactivated user can no longer do anything in the application; their past requests remain.
- Every creation and change is recorded: who changed what.
- The approver is **not** a role and is not managed here; the requester names them on the request (the supervisor from the company directory is proposed), see [roles.md](roles.md).
- **E-commerce approver** is a function an administrator can assign to a user. When a requester asks for e-commerce and the directory names no e-commerce approver for them, the assigned person is proposed as the e-commerce approver. Approval rights still come from being named on the request. The list shows the function next to the role.
- **Assistant** is a function an administrator can assign to a user. An assistant may request cards (new card, change, block, new card after a block) for other people of the allowed companies — typically for the managers they work for — and sees and edits those requests next to their own. The list shows **Assistant** next to the role; assigning or removing it is recorded (*User changed: assistant assigned / removed*). Removing the function also removes the person's access to the requests they filed for other people; their own cards stay.

## Allowed domains

**Administration → Allowed domains** is the list of companies whose people may sign in (see [sign-in.md](sign-in.md)). One entry per company: the **e-mail domain** (the part after the @, for example *company.example*) and the **company** name.

| Field | Rule |
|-------|------|
| E-mail domain | Required, entered like *company.example* (a leading @ and capital letters are tidied up), a real domain name, unique. It **cannot be changed later** |
| Company | Required |
| Status | Active or inactive |

- **+ Add domain** adds a company; from that moment everybody with an address in that domain can sign in and their first sign-in creates a **Requester** account. Nothing else has to be prepared.
- **Edit** changes the company name or switches the domain off. Switching off stops **new** people from signing in; people who already have an account keep it (deactivate them under Users & roles to stop them as well).
- The list also decides whether a request may be saved: the approver and the e-commerce approver named on it (and a card holder an assistant requests a card for) must have an e-mail address from an allowed domain, otherwise they could not sign in to decide.
- Every addition and change is recorded: who changed what.

## Role descriptions (shown on the screen)

| Role | Description |
|------|-------------|
| **Requester** | Any employee: requests cards and changes for themselves and sees only their own |
| **Processor** | Card Office: sees all requests and cards, enters card data and documents, completes requests |
| **Administrator** | Everything a processor does, plus managing users and roles |
