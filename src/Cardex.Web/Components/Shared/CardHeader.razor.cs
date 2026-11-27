using Microsoft.AspNetCore.Components;

namespace Cardex.Web.Components.Shared;

/// <summary>Title (and optional subtitle) bar at the top of a card.</summary>
public partial class CardHeader
{
    [Parameter, EditorRequired] public string Title { get; set; } = "";
    [Parameter] public string? Subtitle { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
