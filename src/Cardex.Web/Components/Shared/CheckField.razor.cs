using Microsoft.AspNetCore.Components;

namespace Cardex.Web.Components.Shared;

/// <summary>A check box with its label; clicking the text toggles it.</summary>
public partial class CheckField
{
    private readonly string _name = "chk-" + Guid.NewGuid().ToString("N");

    [Parameter] public bool Value { get; set; }
    [Parameter] public EventCallback<bool> ValueChanged { get; set; }
    [Parameter] public string Text { get; set; } = "";
    [Parameter] public bool Disabled { get; set; }
}
