# CARDEX — Permissions & Access Control

Keep in sync with `RolePermissions` / `RequestAccessService` (`src/Cardex.Application`) and `AI/Architect.md`.

## Roles

| Role | Code | Audience |
|------|------|----------|
| Requester | `Requester` | Any allowed employee of a club |
| Processor | `Processor` | Card Office (1–2 people) |
| Administrator | `Administrator` | App administration |

**Approver** (code: `Supervisor*` fields, step `PendingSupervisor`) and **E-commerce approver** are not roles. A user may decide on a request only while it waits at *their* step and their e-mail equals the approver / e-commerce approver e-mail on that request (`RequestAccessService.CanApprove`). The requester names the approver freely (the directory supervisor is only proposed); with `NoApproverNeeded` nobody is named and the step is skipped.

**Assistant** (`AppUser.IsAssistant`, assigned by an administrator, carried in `CurrentUserContext.IsAssistant`) is a function, not a role: the person may file requests for other card holders (`RequestAccessService.CanRequestFor`).

**Own request** (`RequestAccessService.IsOwner`): naming the user's e-mail as the card holder (`CardRequest.Email`, verified by the sign-in), **or** filed by the user (`RequesterUserId`) **while they have the assistant function** — removing the function removes access to what they filed for others.

## Permission matrix

| Capability | Requester | Assistant | Named approver | Named e-com approver | Processor | Administrator |
|---|:-:|:-:|:-:|:-:|:-:|:-:|
| Enter the application | yes (allowed-users list) | yes | yes | yes | yes | yes |
| See own requests / cards (filed by them or naming them as holder) | yes | yes | — | — | yes | yes |
| See all requests / cards | — | — | — | — | yes | yes |
| See a request they must approve | — | — | at its step | at its step | yes | yes |
| Create a request (new card; change/block of own card; new card after block) for themselves | yes | yes | — | — | yes | yes |
| Create a request for another card holder (holder e-mail from an allowed domain) | — | yes | — | — | yes | yes |
| Edit a request (until sent to the bank) | own | own | — | — | yes | yes |
| Approve / return / reject | — | — | at approver step | at head step | — | — |
| Send an approved request to the bank (or mark it as sent by hand), mark waiting for signature, enter card data, mark completed | — | — | — | — | yes | yes |
| Add documents | own, while editable | own, while editable | — | — | yes (not rejected) | yes (not rejected) |
| Delete a document | own upload, while editable | own upload, while editable | — | — | yes | yes |
| Export grid (report) | — | — | — | — | yes | yes |

## Enforcement

- Rules live in `Cardex.Application` only; controllers and Razor pages call services.
- A request the user may not see is reported as **not found**, never as forbidden (no information leak).
- Every state change, document upload/download/delete and mail sent is audited (`AuditEntry`).
- Dev: user switching via `DevUsers` / `ActiveDevUser` (Development only). Production authentication is open — see `AI/Architect.md`.

## User and role management

| Capability | Requester | Processor | Administrator |
|---|:-:|:-:|:-:|
| See the *Users & roles* screen | — | — | yes |
| Add a user, change name / e-mail / role / functions (e-commerce approver, assistant), activate or deactivate | — | — | yes |
| See and edit the *Allowed domains* list (who may sign in) | — | — | yes |
| Unlink a user's Microsoft account (repair of the Microsoft binding) | — | — | yes |

Allowed domains (`AllowedDomainService`, administrators only, audited): the domain is stored in lower case without "@", is unique and never changes; switching one off stops new sign-ins only. Signing in itself needs no role (`SignInPolicy`): an active user with that e-mail, a bootstrap address or an active allowed domain; the first sign-in creates a Requester.

Rules (`UserAdminService`, enforced server-side, audited): the user name is the login key and never changes; user name and e-mail are unique; an administrator cannot demote or deactivate themselves; at least one active administrator must remain; a deactivated user can no longer act (the API does not recognise them).

## What the menu shows

| Entry | Shown to |
|---|---|
| My cards & requests / New request | everybody (processors and administrators: *All cards & requests*) |
| To approve | only people with at least one request waiting for their decision |
| Administration → Users & roles, Administration → Allowed domains | administrators |
| Sign out (top bar) | everybody signed in by e-mail code (not in Dev mode) |

The top bar shows role plus **functions**: *Approver* and *E-commerce approver* derived from the requests that name the person (the e-commerce approver can also be assigned), *Assistant* assigned by an administrator.
