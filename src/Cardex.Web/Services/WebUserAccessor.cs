using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace Cardex.Web.Services;

/// <summary>Who is using the web app right now: the signed-in person (cookie) or, in Dev mode, the dev user of the switcher.</summary>
public sealed class WebUserAccessor(AuthOptions auth, CurrentUserOptions dev, AuthenticationStateProvider state)
{
    public Guid? UserId
    {
        get
        {
            if (auth.IsDev) return dev.UserId == Guid.Empty ? null : dev.UserId;

            // The state of a circuit or of a server-rendered request is already known, so this task is complete.
            // Outside a circuit or a rendered page (for example in the Microsoft callback) there is no state yet.
            Task<AuthenticationState> task;
            try { task = state.GetAuthenticationStateAsync(); }
            catch (InvalidOperationException) { return null; }
            if (!task.IsCompletedSuccessfully) return null;
            return Guid.TryParse(task.Result.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
        }
    }
}
