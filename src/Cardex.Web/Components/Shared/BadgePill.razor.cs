using Microsoft.AspNetCore.Components;
using Radzen;

namespace Cardex.Web.Components.Shared;

/// <summary>A small coloured pill (blocked, action chips) with the same look as <see cref="StatusBadge"/>.</summary>
public partial class BadgePill
{
    [Parameter, EditorRequired] public string Text { get; set; } = "";
    [Parameter] public BadgeStyle Style { get; set; } = BadgeStyle.Info;
    [Parameter] public string? Class { get; set; }
}
