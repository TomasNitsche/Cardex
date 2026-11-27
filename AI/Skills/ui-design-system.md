# Skill: CARDEX UI Design System

The design system lives in `src/Cardex.Web/wwwroot/cardex.css` (dark ink + violet). Extend it — do not redesign or hard-code colors.

## Tokens

| Token | Value | Use |
|---|---|---|
| `--primary` | `#1E1B2E` | topbar, headings, primary buttons |
| `--primary-light` / `-dark` | `#2E2A47` / `#14111F` | hover / pressed |
| `--accent` | `#7C3AED` | violet highlights, active nav, brand icon |
| `--surface` / `--surface-elevated` | `#F6F5FA` / `#FFFFFF` | page / cards |
| `--border` | `#E4E2EE` | |
| `--text` / `--text-secondary` / `--text-muted` | `#1B1A26` / `#64748B` / `#94A3B8` | |
| `--success` (+bg) | `#059669` / `#ECFDF5` | **issued card rows** |
| `--warning` (+bg) | `#D97706` / `#FFFBEB` | **open request rows (orange)** |
| `--danger` (+bg) | `#DC2626` / `#FEF2F2` | rejected, blocked |
| `--info` (+bg) | `#0284C7` / `#F0F9FF` | |
| Radius / shadow | `10px` / `14px`, `rgba(30,27,46,…)` | |

## Layout shell

Fixed **topbar** (menu toggle, brand icon + “CARDEX”, user avatar/name/role) + **sidebar** (260 px, collapsible) + **main content**. See `MainLayout.razor`. Sidebar items depend on role:
- Everyone: *My cards & requests* (processor/admin: *All cards & requests*) and *New request*. *To approve & history* (badge only while something waits) only for people with something waiting or a decision history; *Administration → Users & roles* only for administrators. Never show a menu entry that leads nowhere for the person. In Development a *DEV* user switcher sits in the top bar; the top bar shows role plus approver functions (*Requester · Supervisor*).

## Screens

- **Processor grid** — plain table in `.card` with **graded lanes** (`RequestLane`, computed by `RequestWorkflow.LaneOf`): *To process* (Approved — her turn: strong orange row, bronze left bar, solid "To process" badge, "waiting N days"), *In approval* (pale orange, nothing to do yet), *Issued* (green), *Blocked* (red), *Closed* (grey: rejected requests, completed changes). Lane chips with counts above the table filter in one click; To-process rows are always sorted first, the longest waiting at the top. Plus text/status/type filters and Excel (.xlsx) export of the filtered rows.
- **Requester grid** — same data but only own records, **big** rows/cards (large type, generous padding) because there will be 1–2 items; always shows a prominent **“New request”** primary button, and an empty state with a call to action. Click open request → edit form; click processed → read-only detail.
- **Progress track** — `ProgressTrack.razor`: bubbles (done = blue check, current = bronze with ring, failed = red cross, upcoming = grey number) with label, who and date, plus a "what happens next" sentence. Shown on the request detail and the edit form; tiles show only the sentence.
- **Forms** — sectioned cards (A, B, C, D), mandatory markers, inline validation, limit fields with live total check, attachment drop zone.
- **Change request** — same form as a new request, prefilled from the card, with an action panel (block / password reset), a live “original → requested” table and a permanent/temporary choice for limits.

Colors are always via CSS variables, never hard-coded in components. Icons: inline SVG stroke icons as in `MainLayout`.

## Component library (Radzen.Blazor)

Interactive controls are **Radzen.Blazor** components (MIT licence), themed to the tokens above:

- `App.razor` loads, in this order: Radzen `default.css` → `cardex.css` → `radzen-theme.css`. `radzen-theme.css` maps the tokens onto Radzen's `--rz-*` variables (primary = bronze accent, secondary = navy, 8–10 px radii, `Segoe UI`) and holds the grid/badge/field overrides. Change the look there, never with inline styles.
- Mapping: primary action → `RadzenButton ButtonStyle.Primary`; secondary → `ButtonStyle.Base` + `Variant.Outlined`; ghost → `ButtonStyle.Base` + `Variant.Text`; destructive → `ButtonStyle.Danger`; link-like buttons use `Path`.
- Forms keep the `.form-field` cell (label + control + hint) with Radzen controls inside. Dropdowns take a `Data` list with `TextProperty`/`ValueProperty`; side effects go through `ValueChanged`.
- Grids: `RadzenDataGrid` with `GridLines="DataGridGridLines.Horizontal"`; status colours come from `RowRender` adding `row-toprocess|row-open|row-issued|row-blocked|row-closed` (+ `row-clickable`); buttons inside rows are wrapped in an element with `@onclick:stopPropagation`. The processor grid pages by 25 rows and sorts by column; the Excel export covers all filtered rows.
- Messages: `RadzenAlert` (Danger / Success / Info, flat lighter shade); statuses: `StatusBadge` = `RadzenBadge` pill with the tinted colours defined in `radzen-theme.css`.
- Layout and text are Radzen too: `RadzenStack` (flex rows/columns), `RadzenRow`/`RadzenColumn` (12-column grid: form cells `SizeMD="6"`, detail cards `SizeMD="6"`, tiles `SizeLG="6" SizeXL="4"`), `RadzenText` (`TextStyle` + `TagName` for h1-h3, p, span, div), `RadzenLink`, `RadzenSeparator`. The design-system class stays on the component (e.g. `RadzenText ... class="card-title"`), the typography variables are mapped in `radzen-theme.css`.
- Shared building blocks (`Components/Shared`): `PageHeader` (breadcrumb + title + actions), `CardHeader`, `FormField` (label + control + hint), `CheckField`, `InfoRow` (replaces `dl.kv`), `Notice` (alert), `EmptyState`, `DocumentItem`, `BadgePill`, `StatusBadge`, `LaneChip` (a `RadzenButton`), `CardRowActions`, `ChangeLinesGrid`.
- Still plain HTML: the semantic landmarks (`header`, `nav`, `main`), `NavLink` items with inline SVG icons, the attachment drop zone (Radzen cannot hand a Blazor Server circuit an `IBrowserFile`, so `InputFile` stays), the Blazor error bar and `ReconnectModal` (framework template).
