using Cardex.Application.DTOs;
using Microsoft.AspNetCore.Components;

namespace Cardex.Web.Components.Shared;

/// <summary>Actions on an issued card; the wrapper stops the click from opening the row or tile itself.</summary>
public partial class CardRowActions
{
    private const string ChangeMode = "change";
    private const string ReissueMode = "reissue";

    [Inject] private NavigationManager Nav { get; set; } = null!;

    [Parameter, EditorRequired] public CardRequestRow Row { get; set; } = null!;

    private void Go(string mode) => Nav.NavigateTo($"/requests/from/{Row.Id}/{mode}");
}
