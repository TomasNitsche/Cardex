# Prompt: New Repository / Service Feature

You are working in the CARDEX solution (Clean Architecture, .NET 10, Blazor Web App + REST API).
Use `AI/Skills/architecture-overview.md`, `AI/Skills/coding-conventions.md` and `AI/Skills/domain-and-workflow.md` as ground truth.

When adding a feature that touches persistence:

1. Define/extend the interface in `Cardex.Application/Interfaces/{Repositories|Services}`.
2. Add/update DTOs and static mappers in `Cardex.Application/Mappings/`.
3. Implement the repository once in `Infrastructure/Persistence/Repositories` (EF Core), add the entity configuration in `Persistence/Configurations`, create a migration (`dotnet ef migrations add`, see `database/README.md`) and register it in `DependencyInjection.cs`.
4. Register in `Cardex.Infrastructure/DependencyInjection.cs` for both providers.
5. Expose via a thin controller in `Cardex.Api` if the UI needs it; the build regenerates `contracts/contract.yaml`.
6. Build UI in `Cardex.Web` with Radzen + `cardex.css`; keep copy in the central texts location.
7. Write an audit entry for every state change.
8. Enforce permissions via `RolePermissions` / `RequestAccessService`.
9. Build, add/update tests in `tests/Cardex.Application.Tests`, run `dotnet test`.
10. **Update the documentation** (`AI/Skills/documentation-upkeep.md`): `docs/business/` plus the `docs/help/<audience>.md` of each affected role, then `dotnet test --filter DocumentationTests`. A feature without its documentation is not done.

Ask for exact requirements (fields, validation, permissions) if not provided.
