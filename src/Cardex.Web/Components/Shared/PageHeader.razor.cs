using Microsoft.AspNetCore.Components;

namespace Cardex.Web.Components.Shared;

/// <summary>One step of the breadcrumb; without a path it is plain text (the current page).</summary>
public sealed record Crumb(string Text, string? Path = null);

/// <summary>Breadcrumb, page title and the primary actions of a page.</summary>
public partial class PageHeader
{
    [Parameter] public IReadOnlyList<Crumb> Crumbs { get; set; } = [];
    [Parameter] public string Title { get; set; } = "";
    /// <summary>Content rendered right after the title text, e.g. status badges.</summary>
    [Parameter] public RenderFragment? TitleContent { get; set; }
    [Parameter] public RenderFragment? Actions { get; set; }
}
