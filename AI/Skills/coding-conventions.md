# Skill: CARDEX Coding Conventions

Standard Clean Architecture conventions for .NET; match the surrounding code.

- Target framework: .NET 10, `Nullable` + `ImplicitUsings` enabled.
- Namespaces follow folder structure (`Cardex.<Project>.<Folder>`).
- Cross-layer interfaces live in `Cardex.Application/Interfaces/{Repositories|Services|Integrations}`.
- Mapping: static methods in `Cardex.Application/Mappings/*Mapper.cs`. No AutoMapper / reflection mappers.
- One repository implementation per interface on EF Core (`Persistence/Repositories`), used by both providers. Schema changes = a migration (`dotnet ef migrations add`, see `database/README.md`); no Dapper, no raw SQL, no stored procedures.
- **Blazor (`Cardex.Web`)**
  - Interactive Server mode set **globally** on `<Routes>` in `App.razor`; never `@rendermode` on pages.
  - All markup is built from **Radzen.Blazor** components (MIT): `RadzenStack`/`RadzenRow`/`RadzenColumn` for layout, `RadzenText` for headings and paragraphs (`TagName`), `RadzenButton`, `RadzenLink`, `RadzenTextBox`/`RadzenNumeric`/`RadzenDatePicker`/`RadzenDropDown`/`RadzenCheckBox`, `RadzenDataGrid`, `RadzenCard`, `RadzenAlert`, `RadzenBadge`. Do not hand-write `<div>`, `<p>`, `<h1..h6>`, `<button>`, `<input>`, `<select>` or `<table>` markup. The existing design-system CSS classes stay on the Radzen components (`class="card-title"`, `class="form-field"` ...), so the look does not change. Plain HTML remains only for the semantic landmarks (`header`/`nav`/`main`), inline `span`/`strong`/`svg`, the `InputFile` drop zone, the Blazor framework error bar and `ReconnectModal`. Colours/radii of Radzen are mapped onto the CARDEX tokens in `wwwroot/radzen-theme.css` (loaded after Radzen `default.css` and `cardex.css`); never use Radzen's own palette.
  - Repeating UI patterns are shared components in `Components/Shared` (`PageHeader`, `CardHeader`, `FormField`, `CheckField`, `InfoRow`, `Notice`, `EmptyState`, `DocumentItem`, `BadgePill`, `StatusBadge`, `LaneChip`, `ChangeLinesGrid`, `CardRowActions`); use them instead of repeating the markup.
  - Every component and page with code is split in two files: markup in `X.razor`, code in `X.razor.cs` (`public partial class X`, `[Inject]` properties instead of `@inject`, explicit `using`s because `_Imports.razor` does not apply to `.cs` files). No `@code` blocks.
  - All UI text is English (see `AI/Skills/ui-design-system.md`).
  - Pages are thin: logic in Application services, calls via `CardexApiClient`.
- **API:** thin controllers; business logic in Application services; current user from `CurrentUserAccessor`.
- **Audit:** every state change, upload, approval, e-mail sent → `AuditEntry`.
- **Security/privacy:** never log or persist full card numbers (last 4 only), never log attachment contents or ID-document metadata, check access to a request through `RequestAccessService` (a Requester must never read another user's request — enforce in the Application layer, not the UI).
- **Validation:** mandatory-field and limit rules (total ≤ cash + non-cash, ≤ card-type maximum) live in Application (validators/services), and the UI only displays their result.
- **Tests:** xUnit, `public sealed class <Thing>Tests`, `[Fact]`/`[Theory]`, method names `Behavior_expected_outcome`, small private static fixture helpers, no mocking framework (in-memory fakes). Projects: `Cardex.Application.Tests`, `Cardex.Infrastructure.Tests`.
- Prefer minimal, targeted diffs; match the brace/format style of the touched file.
