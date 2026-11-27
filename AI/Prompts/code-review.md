# Prompt: Code Review

Review the current diff of the CARDEX solution against `AI/Skills/architecture-overview.md`, `AI/Skills/coding-conventions.md` and `PERMISSIONS.md`.

Check: documentation updated for any user-visible change (`docs/business/` + the `docs/help/<audience>.md` of each affected role, no other audience's capabilities in a help file); layering/dependency direction; no AutoMapper; paired InMemory + SQL repositories registered in `DependencyInjection.cs`; Dapper + stored procedures only; audit entries on state changes; permissions via `RolePermissions`/`RequestAccessService` (a Requester can never read another user's request); no full card numbers or attachment contents in logs/DB; global render mode only; styling via `cardex.css` tokens (no hard-coded colors); `contract.yaml` not hand-edited; new NuGet packages free/OSS; ordinary correctness bugs.

Report only verified findings with file/line, a one-sentence defect and a concrete failure scenario, most severe first.
