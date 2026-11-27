using Cardex.Application.DTOs;
using Microsoft.AspNetCore.Components;

namespace Cardex.Web.Components.Shared;

public partial class ProgressTrack
{
    [Parameter, EditorRequired] public IReadOnlyList<ProgressStepDto> Steps { get; set; } = [];
    [Parameter] public string? NextText { get; set; }

    private static string StateClass(StepState state) => state.ToString().ToLowerInvariant();
}
