using Cardex.Application.DTOs;
using Microsoft.AspNetCore.Components;

namespace Cardex.Web.Components.Shared;

/// <summary>"Field - original - requested" table of a change request.</summary>
public partial class ChangeLinesGrid
{
    [Parameter, EditorRequired] public IEnumerable<ChangeLineDto> Lines { get; set; } = [];
}
