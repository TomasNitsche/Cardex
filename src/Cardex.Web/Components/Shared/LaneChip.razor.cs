using Microsoft.AspNetCore.Components;

namespace Cardex.Web.Components.Shared;

/// <summary>A filter chip of the processor grid: lane name plus the number of rows in it.</summary>
public partial class LaneChip
{
    [Parameter, EditorRequired] public string Text { get; set; } = "";
    [Parameter] public int Count { get; set; }
    /// <summary>The lane colour class, e.g. <c>lane-chip-open</c>.</summary>
    [Parameter] public string? Class { get; set; }
    [Parameter] public bool Active { get; set; }
    [Parameter] public EventCallback Click { get; set; }
}
