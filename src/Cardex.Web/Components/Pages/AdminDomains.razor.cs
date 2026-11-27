using Cardex.Application.DTOs;
using Cardex.Web.Components.Shared;
using Cardex.Web.Services;
using Microsoft.AspNetCore.Components;
using Radzen;

namespace Cardex.Web.Components.Pages;

public partial class AdminDomains
{
    private static readonly List<Crumb> _crumbs = [new("Cardex"), new("Administration")];

    [Inject] private CardexApiClient Api { get; set; } = null!;

    private List<AllowedDomainDto>? _domains;
    private string? _loadError;
    private bool _forbidden;
    private bool _editing;
    private bool _busy;
    private Guid? _editId;
    private AllowedDomainInput _input = new();
    private List<string> _errors = [];
    private string? _message;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _domains = (await Api.GetAllowedDomainsAsync()).ToList();
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            _forbidden = true;
        }
        catch (Exception ex)
        {
            _loadError = $"The domains could not be loaded: {ex.Message}";
        }
    }

    private void StartCreate()
    {
        _editId = null;
        _input = new AllowedDomainInput();
        _errors = [];
        _message = null;
        _editing = true;
    }

    private void StartEdit(AllowedDomainDto d)
    {
        _editId = d.Id;
        _input = new AllowedDomainInput { Domain = d.Domain, CompanyName = d.CompanyName, IsActive = d.IsActive };
        _errors = [];
        _message = null;
        _editing = true;
    }

    private void Cancel() => _editing = false;

    private static void RenderRow(RowRenderEventArgs<AllowedDomainDto> args)
    {
        if (args.Data is { IsActive: false }) args.Attributes["class"] = "row-closed";
    }

    private async Task Save()
    {
        _busy = true;
        _errors = [];
        try
        {
            var result = _editId is null ? await Api.CreateAllowedDomainAsync(_input) : await Api.UpdateAllowedDomainAsync(_editId.Value, _input);
            if (!result.Success) { _errors = result.Errors; return; }

            _message = _editId is null ? "The domain was added." : "The domain was saved.";
            _editing = false;
            _domains = (await Api.GetAllowedDomainsAsync()).ToList();
        }
        catch (Exception ex)
        {
            _errors = [$"Saving failed: {ex.Message}"];
        }
        finally
        {
            _busy = false;
        }
    }
}
