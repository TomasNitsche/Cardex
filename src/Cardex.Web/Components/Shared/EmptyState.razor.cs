using Microsoft.AspNetCore.Components;

namespace Cardex.Web.Components.Shared;

/// <summary>Centred "nothing here" block; the hero variant is the first screen of a requester without cards.</summary>
public partial class EmptyState
{
    [Parameter] public string? Icon { get; set; }
    [Parameter] public string? Title { get; set; }
    [Parameter] public string? Text { get; set; }
    [Parameter] public bool Hero { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
