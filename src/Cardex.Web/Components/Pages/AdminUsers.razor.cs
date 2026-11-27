using Cardex.Application;
using Cardex.Application.DTOs;
using Cardex.Domain.Enums;
using Cardex.Web.Components.Shared;
using Cardex.Web.Services;
using Microsoft.AspNetCore.Components;
using Radzen;

namespace Cardex.Web.Components.Pages;

public partial class AdminUsers
{
    private sealed record RoleOption(UserRole Value, string Text);

    private static readonly List<RoleOption> _roles =
        Enum.GetValues<UserRole>().Select(r => new RoleOption(r, RolePermissions.Label(r))).ToList();

    private static readonly List<Crumb> _crumbs = [new("Cardex"), new("Administration")];

    [Inject] private CardexApiClient Api { get; set; } = null!;

    private List<UserAdminDto>? _users;
    private Guid _meId;
    private string? _loadError;
    private bool _forbidden;
    private bool _editing;
    private bool _busy;
    private Guid? _editId;
    private UserAdminInput _input = new();
    private List<string> _errors = [];
    private string? _message;
    private bool _editHasMicrosoft;
    private bool _confirmUnlink;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _meId = (await Api.GetMeAsync())?.Id ?? Guid.Empty;
            _users = (await Api.GetUsersAsync()).ToList();
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            _forbidden = true;
        }
        catch (Exception ex)
        {
            _loadError = $"The users could not be loaded: {ex.Message}";
        }
    }

    private void StartCreate()
    {
        _editId = null;
        _input = new UserAdminInput();
        _errors = [];
        _message = null;
        _editing = true;
    }

    private void StartEdit(UserAdminDto u)
    {
        _editId = u.Id;
        _input = new UserAdminInput { UserName = u.UserName, DisplayName = u.DisplayName, Email = u.Email, Role = u.Role, IsActive = u.IsActive, IsECommerceApprover = u.IsECommerceApprover, IsAssistant = u.IsAssistant };
        _editHasMicrosoft = u.HasMicrosoftIdentity;
        _confirmUnlink = false;
        _errors = [];
        _message = null;
        _editing = true;
    }

    private void Cancel() => _editing = false;

    private static void RenderRow(RowRenderEventArgs<UserAdminDto> args)
    {
        if (args.Data is { IsActive: false }) args.Attributes["class"] = "row-closed";
    }

    private async Task UnlinkMicrosoft()
    {
        if (_editId is null) return;
        _busy = true;
        _errors = [];
        try
        {
            var result = await Api.UnlinkMicrosoftAsync(_editId.Value);
            if (!result.Success) { _errors = result.Errors; return; }

            _message = $"The Microsoft account of {_input.UserName} was unlinked. The next sign-in with Microsoft binds the account again.";
            _editHasMicrosoft = false;
            _confirmUnlink = false;
            _editing = false;
            _users = (await Api.GetUsersAsync()).ToList();
        }
        catch (Exception ex)
        {
            _errors = [$"Unlinking failed: {ex.Message}"];
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task Save()
    {
        _busy = true;
        _errors = [];
        try
        {
            var result = _editId is null ? await Api.CreateUserAsync(_input) : await Api.UpdateUserAsync(_editId.Value, _input);
            if (!result.Success) { _errors = result.Errors; return; }

            _message = _editId is null ? $"User {_input.UserName} was added." : $"User {_input.UserName} was saved.";
            _editing = false;
            _users = (await Api.GetUsersAsync()).ToList();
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

    private static string RoleHelp(UserRole role) => role switch
    {
        UserRole.Requester => "Any employee: requests cards and changes for themselves and sees only their own.",
        UserRole.Processor => "Card Office: sees all requests and cards, enters card data and documents, completes requests.",
        UserRole.Administrator => "Everything a processor does, plus managing users and roles.",
        _ => ""
    };
}
