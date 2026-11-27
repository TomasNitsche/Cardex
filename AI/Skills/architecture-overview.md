# Skill: CARDEX Architecture Overview

Use whenever you reason about where new code belongs. If unsure, open an equivalent existing file and follow it.

## Layers (Clean Architecture)

- `src/Cardex.Domain` — Entities, enums, domain rules. **No external dependencies.**
- `src/Cardex.Application` — DTOs, interfaces (`Interfaces/Repositories`, `Interfaces/Services`, `Interfaces/Integrations`), services, static mappers (`Mappings/`), role/permission rules. Depends on Domain only.
- `src/Cardex.Infrastructure` — Implements Application interfaces: EF Core (`Persistence/`: DbContext, Configurations, Repositories, Migrations; SQL Server or in-memory store), file storage (`Storage/`), integrations (`Integrations/`). Wired in `DependencyInjection.cs`.
- `src/Cardex.Api` — Thin REST controllers, DI wiring, middleware (dev user context, unauthorized handling), OpenAPI generation to `contracts/`.
- `src/Cardex.Web` — Blazor Web App (.NET 10, Interactive Server). Talks to the API via a typed `CardexApiClient` (`HttpClient`) and references `Cardex.Application` for DTOs. Radzen.Blazor components themed by `radzen-theme.css` on top of `cardex.css`.

Dependency direction: Web → Application ← Infrastructure; Api → Application + Infrastructure; Application → Domain. Never the reverse.

## Where things go

| I need to add… | Put it in |
|---|---|
| Entity / enum / state rule | `Domain/Entities`, `Domain/Enums` |
| DTO | `Application/DTOs/<Area>` |
| Entity ⇄ DTO mapping | `Application/Mappings/<Name>Mapper.cs` (static) |
| Business logic / workflow transition | `Application/Services` |
| Permission rule | `Application/RolePermissions.cs` / `RequestAccessService` |
| Repository contract | `Application/Interfaces/Repositories` |
| External system contract | `Application/Interfaces/Integrations` |
| Repository (one for both providers) + EF configuration + migration | `Infrastructure/Persistence/Repositories`, `.../Configurations`, `.../Migrations` |
| REST endpoint | `Api/Controllers` (thin) |
| Page / component | `Web/Components/Pages`, `Web/Components/Shared` |

## Rules

1. No AutoMapper — static mappers.
2. New repository/service ⇒ in-memory **and** SQL implementation, registered in `DependencyInjection.cs` per `Persistence:Provider`.
3. Free/OSS NuGet packages only.
4. `contracts/contract.yaml` is generated — never hand-edit.
5. All state changes go through the audit log.
6. Full spec: `AI/Architect.md`, permissions: `PERMISSIONS.md`.
