using Cardex.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Hosting;

namespace Cardex.Web.Components.Shared;

/// <summary>Sidebar footer: a button that opens a small menu upwards with the system info and the application version.</summary>
public partial class AppInfoMenu
{
    [Inject] private IHostEnvironment Environment { get; set; } = null!;

    private bool _open;

    private void Toggle() => _open = !_open;

    private void Close() => _open = false;
}
