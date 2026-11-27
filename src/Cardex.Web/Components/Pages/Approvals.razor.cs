using Cardex.Application.DTOs;
using Cardex.Web.Components.Shared;
using Cardex.Web.Services;
using Microsoft.AspNetCore.Components;
using Radzen;

namespace Cardex.Web.Components.Pages;

public partial class Approvals
{
    private static readonly List<Crumb> _crumbs = [new("Cardex"), new("Approvals")];

    [Inject] private CardexApiClient Api { get; set; } = null!;
    [Inject] private NavigationManager Nav { get; set; } = null!;

    private List<CardRequestRow> _rows = [];
    private List<ApprovalHistoryRow> _history = [];
    private bool _loading = true;

    private void Open(Guid id) => Nav.NavigateTo($"/requests/{id}");

    private void OpenHistory(ApprovalHistoryRow h)
    {
        if (h.CanOpen) Open(h.RequestId);
    }

    private static void RenderOpenRow(RowRenderEventArgs<CardRequestRow> args) =>
        args.Attributes["class"] = "row-open row-clickable";

    private static void RenderHistoryRow(RowRenderEventArgs<ApprovalHistoryRow> args)
    {
        if (args.Data is { CanOpen: true }) args.Attributes["class"] = "row-clickable";
    }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _rows = (await Api.GetApprovalsAsync()).ToList();
            _history = (await Api.GetApprovalHistoryAsync()).ToList();
        }
        finally { _loading = false; }
    }
}
