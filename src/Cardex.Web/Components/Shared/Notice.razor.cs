using Microsoft.AspNetCore.Components;
using Radzen;

namespace Cardex.Web.Components.Shared;

/// <summary>A message box (info / success / error) in the CARDEX look; optionally lists validation errors.</summary>
public partial class Notice
{
    [Parameter] public AlertStyle Style { get; set; } = AlertStyle.Info;
    [Parameter] public IReadOnlyList<string>? Errors { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
