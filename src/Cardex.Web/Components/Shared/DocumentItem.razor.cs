using Microsoft.AspNetCore.Components;

namespace Cardex.Web.Components.Shared;

/// <summary>A file line (name, meta, actions) in the attachment lists.</summary>
public partial class DocumentItem
{
    [Parameter, EditorRequired] public string Name { get; set; } = "";
    [Parameter] public string? Meta { get; set; }
    /// <summary>The action buttons of the line.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
