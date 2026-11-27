---
title: Managing users, roles and allowed domains
audience: administrator
order: 5
reviewed: 2026-11-26
---

# Managing users and roles

As an administrator you decide **who may use CARDEX and in which role**. You find it under **Administration → Users & roles**. You can also do everything a processor does (see the processor guide) and request a card for yourself.

## Roles

| Role | Who | What they can do |
|------|-----|------------------|
| **Requester** | any employee | Request cards and changes for themselves; see only their own |
| **Processor** | Card Office | See all requests and cards, enter card data and documents, complete requests |
| **Administrator** | application administrators | Everything a processor does, plus this screen |

**Approver** is not a role — you do not manage it here. A person is an approver because requests name them; the requester chooses the approver (the supervisor from the company directory is proposed) and answers for the choice.

**E-commerce approver** is a function you can assign to a user (tick it on the user's form). It is used when the company directory names no e-commerce approver for a requester; the assigned person is then proposed on the request.

**Assistant** is a function you can assign to a user (tick **Assistant (requests cards for other people)** on the user's form) — for example to an assistant who files card requests for several managers. The person may then request cards (new card, change, block, new card after block) for anybody from an allowed company and sees those requests next to their own. If you remove the function, the person no longer sees the requests they filed for others — only their own cards; to stop all access, deactivate the user. The list of users shows **Assistant** next to the role, and the change is recorded in the history.

## Who is added automatically

Everyone from a company on the list of allowed domains (see below) gets the **Requester** role automatically the first time they sign in to CARDEX. You do not need to add them. Only people whose company is not on the list need **+ Add user**. You assign **Processor** and **Administrator** yourself; they are never assigned automatically.

## Make someone a processor

1. Open **Administration → Users & roles**.
2. Find the person in the list and click **Edit** (or **+ Add user** if they are not listed).
3. Set **Role** to **Processor** and click **Save**.

The person gets the register **All cards & requests** the next time the page loads. Several processors are possible; they all see the same register.

## Add a user

Click **+ Add user** and fill in:

- **User name** — the login name; no spaces; unique; **it cannot be changed later**.
- **Name** and **E-mail** — both required; the e-mail must be unique.
- **Role**, **Status** (active) and, if needed, the functions **E-commerce approver** and **Assistant (requests cards for other people)**.

## Change or deactivate a user

**Edit** changes name, e-mail, role and status. Untick **Active** to stop a person from using the application: they can no longer do anything, and their past requests remain.

## Allowed domains — who may sign in

People sign in with a one-time code sent to their e-mail address (see the requester guide). **Administration → Allowed domains** is the list of companies whose people may do that: one entry per company with its **e-mail domain** (the part after the @, for example *company.example*) and its name.

- **+ Add domain**, fill in the **E-mail domain** and the **Company**, **Save**. From now on everybody with an address in that domain can sign in; their first sign-in creates a **Requester** account. You do not add the people one by one.
- **Edit** changes the company name or the **Active** tick. Switching a domain off stops **new** people from signing in; people who already have an account keep it — deactivate them under **Users & roles** to stop them as well.
- A request cannot be saved while its **approver** (or, with e-commerce, its **e-commerce approver**, or the card holder an assistant requests a card for) has an address from a domain that is not on the list — they could not sign in to decide. If a requester reports that message, add the company's domain.
- A person you add under **Users & roles** can sign in whatever their domain is, until you deactivate them.
- The first sign-in only gives the **Requester** role. Make someone a processor or administrator under **Users & roles**.
- Every change of the list is recorded.

The very first administrator exists because their address is named in the application's settings; that person signs in like everybody else and is created as **Administrator**.

## A person cannot sign in with Microsoft any more

The account of a person who signs in with Microsoft is bound to their Microsoft account at the first sign-in. If IT created that Microsoft account again, or a wrong one was bound, the person is refused by Microsoft sign-in (they can still use an e-mail code). Open **Administration → Users & roles**, click **Edit** on the person and, under **Microsoft sign-in**, click **Unlink Microsoft account** and then **Yes, unlink**. Role, requests and history stay; the next sign-in with Microsoft binds the account again. The action is recorded.

## Rules that protect the application

- You cannot demote or deactivate **yourself** — ask another administrator.
- At least **one active administrator** must always remain.
- Every creation and change is recorded.

The list marks you with **you**; inactive users are greyed out.
