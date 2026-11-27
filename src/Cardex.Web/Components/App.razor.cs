using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Components.Web;
using static Microsoft.AspNetCore.Components.Web.RenderMode;

namespace Cardex.Web.Components;

public partial class App
{
    [CascadingParameter] private HttpContext HttpContext { get; set; } = default!;

    /// <summary>
    /// Every page is interactive except the ones marked [ExcludeFromInteractiveRouting] (the sign-in page): it has to be
    /// rendered by the server for a single request because it sets the sign-in cookie.
    /// </summary>
    private IComponentRenderMode? RenderModeForPage => HttpContext.GetEndpoint()?.Metadata.GetMetadata<ExcludeFromInteractiveRoutingAttribute>() is null ? InteractiveServer : null;
}
