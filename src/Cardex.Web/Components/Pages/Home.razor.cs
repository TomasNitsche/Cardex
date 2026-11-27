using Cardex.Application;
using Cardex.Application.DTOs;
using Cardex.Application.Services;
using Cardex.Domain.Enums;
using Cardex.Web.Components.Shared;
using Cardex.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Radzen;

namespace Cardex.Web.Components.Pages;

public partial class Home
{
    private sealed record FilterOption(string Value, string Text);

    private static readonly List<FilterOption> _statusOptions =
        Enum.GetValues<RequestStatus>().Select(s => new FilterOption(s.ToString(), RequestWorkflow.Label(s))).ToList();

    private static readonly List<FilterOption> _typeOptions =
        Enum.GetValues<RequestType>().Select(t => new FilterOption(t.ToString(), RequestWorkflow.Label(t))).ToList();

    private static readonly List<Crumb> _processorCrumbs = [new("Cardex"), new("Register")];
    private static readonly List<Crumb> _requesterCrumbs = [new("Cardex"), new("My cards")];

    [Inject] private CardexApiClient Api { get; set; } = null!;
    [Inject] private NavigationManager Nav { get; set; } = null!;
    [Inject] private IJSRuntime Js { get; set; } = null!;

    private List<CardRequestRow> _rows = [];
    private bool _loading = true;
    private bool _isProcessor;
    private string? _error;
    private string _search = "";
    private string? _statusFilter;
    private string? _typeFilter;
    private RequestLane? _lane;

    // The processor's own work first (the longest waiting at the top), then the rest by last activity.
    private IReadOnlyList<CardRequestRow> Filtered => _rows.Where(Matches)
        .OrderBy(r => r.Lane == RequestLane.ToProcess ? 0 : 1)
        .ThenBy(r => r.Lane == RequestLane.ToProcess ? r.UpdatedAt.Ticks : -r.UpdatedAt.Ticks)
        .ToList();

    private int Count(RequestLane lane) => _rows.Count(r => r.Lane == lane);

    private void ToggleLane(RequestLane lane) => _lane = _lane == lane ? null : lane;

    private static string WaitingText(CardRequestRow r)
    {
        var days = (int)(DateTime.UtcNow - r.UpdatedAt).TotalDays;
        return days <= 0 ? "today" : days == 1 ? "1 day" : $"{days} days";
    }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var me = await Api.GetMeAsync();
            _isProcessor = me?.Role is "Processor" or "Administrator";
            _rows = (_isProcessor ? await Api.GetAllAsync() : await Api.GetMineAsync()).ToList();
        }
        catch (Exception ex)
        {
            _error = $"The data could not be loaded: {ex.Message}";
        }
        finally
        {
            _loading = false;
        }
    }

    private bool Matches(CardRequestRow r)
    {
        if (_lane is not null && r.Lane != _lane) return false;
        if (!string.IsNullOrEmpty(_statusFilter) && r.Status.ToString() != _statusFilter) return false;
        if (!string.IsNullOrEmpty(_typeFilter) && r.Type.ToString() != _typeFilter) return false;
        if (string.IsNullOrWhiteSpace(_search)) return true;
        var q = _search.Trim();
        return Contains(r.HolderName, q) || Contains(r.CompanyName, q) || Contains(r.CardLast4, q)
               || Contains(r.CardTypeName, q) || r.Number.ToString() == q.TrimStart('#');
    }

    private static bool Contains(string? value, string q) => value?.Contains(q, StringComparison.OrdinalIgnoreCase) == true;

    private static string RowClass(CardRequestRow r) => r.Lane switch
    {
        RequestLane.ToProcess => "row-toprocess",
        RequestLane.InApproval => "row-open",
        RequestLane.Issued => "row-issued",
        RequestLane.Blocked => "row-blocked",
        _ => "row-closed"
    };

    private static void RenderRow(RowRenderEventArgs<CardRequestRow> args)
    {
        if (args.Data is { } r) args.Attributes["class"] = RowClass(r) + " row-clickable";
    }

    private static string TileClass(CardRequestRow r) =>
        r.IsBlocked ? "tile-blocked" : r.IsIssued ? "tile-issued" : r.Status is RequestStatus.Rejected or RequestStatus.Completed ? "tile-closed" : "tile-open";

    private void NewRequest() => Nav.NavigateTo("/requests/new");

    private void Open(CardRequestRow r) =>
        Nav.NavigateTo(r.CanEdit && !_isProcessor ? $"/requests/{r.Id}/edit" : $"/requests/{r.Id}");

    /// <summary>Exports exactly what the grid currently shows (filters applied) as an Excel workbook.</summary>
    private async Task ExportExcel()
    {
        var bytes = RegisterExcelExporter.Build(Filtered);
        await Js.InvokeVoidAsync("cardexDownloadFile", $"cardex-export-{DateTime.Now:yyyyMMdd-HHmm}.xlsx",
            RegisterExcelExporter.ContentType, Convert.ToBase64String(bytes));
    }
}
