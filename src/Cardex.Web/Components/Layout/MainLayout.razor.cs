using Cardex.Application.DTOs;
using Cardex.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Cardex.Web.Components.Layout;

public partial class MainLayout : LayoutComponentBase, IDisposable
{
    private sealed record DevUserOption(string Key, string Text);

    [Inject] private CardexApiClient Api { get; set; } = null!;
    [Inject] private CurrentUserOptions CurrentUser { get; set; } = null!;
    [Inject] private AuthOptions Auth { get; set; } = null!;
    [Inject] private DevUserSwitcher DevSwitcher { get; set; } = null!;
    [Inject] private NavigationManager Nav { get; set; } = null!;

    private bool _sidebarCollapsed;
    private CurrentUserDto? _me;

    private bool _isProcessor => _me?.Role is "Processor" or "Administrator";
    private bool _isAdmin => _me?.Role == "Administrator";

    private string SidebarClass => _sidebarCollapsed ? "collapsed" : "open";
    private string MainClass => _sidebarCollapsed ? "expanded" : "";

    private IEnumerable<DevUserOption> DevUsers => DevSwitcher.Users.Select(u => new DevUserOption(u.Key, $"{u.DisplayName} — {u.Role}"));

    protected override async Task OnInitializedAsync()
    {
        Nav.LocationChanged += OnLocationChanged;
        await LoadMeAsync();
    }

    // The badge and the role-dependent menu are refreshed on navigation (cheap call).
    private async void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        await LoadMeAsync();
        await InvokeAsync(StateHasChanged);
    }

    private async Task LoadMeAsync()
    {
        try { _me = await Api.GetMeAsync(); }
        catch { _me = null; }
    }

    private void SwitchUser(string? key)
    {
        DevSwitcher.Switch(key ?? "");
        // A full reload starts a fresh circuit, so no page keeps data of the previous user.
        Nav.NavigateTo("/", forceLoad: true);
    }

    // Dev mode knows the initials from its settings; a signed-in person's come from their name ("Eva Nova" -> "EN").
    private string Initials => Auth.IsDev && !string.IsNullOrEmpty(CurrentUser.Initials) ? CurrentUser.Initials : InitialsOf(_me?.DisplayName);

    private static string InitialsOf(string? name)
    {
        var words = (name ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length switch
        {
            0 => "?",
            1 => words[0][..1].ToUpperInvariant(),
            _ => $"{words[0][..1]}{words[^1][..1]}".ToUpperInvariant()
        };
    }

    private void SignOut() => Nav.NavigateTo("/signout", forceLoad: true);

    private void ToggleSidebar() => _sidebarCollapsed = !_sidebarCollapsed;

    public void Dispose() => Nav.LocationChanged -= OnLocationChanged;
}
