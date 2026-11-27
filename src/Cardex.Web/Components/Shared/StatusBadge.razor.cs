using Cardex.Application;
using Cardex.Domain.Enums;
using Microsoft.AspNetCore.Components;
using Radzen;

namespace Cardex.Web.Components.Shared;

public partial class StatusBadge
{
    [Parameter, EditorRequired] public RequestStatus Status { get; set; }

    /// <summary>The processor grid speaks the processor's language: an approved request is "To process" — it is her turn.</summary>
    [Parameter] public bool ForProcessor { get; set; }

    private bool ToProcess => ForProcessor && Status == RequestStatus.Approved;

    private string Text => ToProcess ? "To process" : RequestWorkflow.Label(Status);

    private string? Tooltip => ToProcess ? "Approved — waiting for Card Office to check it and send it to the bank" : null;

    private BadgeStyle Style => ToProcess ? BadgeStyle.Primary : Status switch
    {
        RequestStatus.New => BadgeStyle.Info,
        RequestStatus.ReturnedForCompletion => BadgeStyle.Warning,
        RequestStatus.PendingSupervisor or RequestStatus.PendingHeadApproval => BadgeStyle.Warning,
        RequestStatus.Approved or RequestStatus.SentToBank or RequestStatus.AwaitingSignature => BadgeStyle.Secondary,
        RequestStatus.Rejected => BadgeStyle.Danger,
        RequestStatus.Completed => BadgeStyle.Success,
        _ => BadgeStyle.Info
    };
}
