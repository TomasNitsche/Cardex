using Microsoft.AspNetCore.Components;

namespace Cardex.Web.Components.Shared;

/// <summary>One "label - value" line of a read-only detail card.</summary>
public partial class InfoRow
{
    [Parameter, EditorRequired] public string Label { get; set; } = "";
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
