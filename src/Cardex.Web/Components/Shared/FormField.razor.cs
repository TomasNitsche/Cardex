using Microsoft.AspNetCore.Components;

namespace Cardex.Web.Components.Shared;

/// <summary>A form cell: label (with the required marker), the control and an optional hint underneath.</summary>
public partial class FormField
{
    [Parameter] public string? Label { get; set; }
    [Parameter] public bool Required { get; set; }
    [Parameter] public string? Hint { get; set; }
    [Parameter] public bool HintIsError { get; set; }
    [Parameter] public string? Class { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
