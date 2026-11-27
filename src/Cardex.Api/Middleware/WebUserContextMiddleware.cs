using Cardex.Application.Interfaces.Repositories;

namespace Cardex.Api.Middleware;

/// <summary>
/// The user is identified by the X-Cardex-User-Id header that Cardex.Web sends for the person who signed in there.
/// The header is only trustworthy because <see cref="ApiKeyMiddleware"/> lets nobody but the web app reach the API
/// (outside Development a shared key is mandatory). A deactivated or unknown user simply has no user context.
/// </summary>
public sealed class WebUserContextMiddleware(RequestDelegate next)
{
    public const string UserIdHeader = "X-Cardex-User-Id";

    public async Task InvokeAsync(HttpContext context, Security.CurrentUserAccessor accessor, IUserRepository users)
    {
        if (context.Request.Headers.TryGetValue(UserIdHeader, out var header) && Guid.TryParse(header.ToString(), out var userId))
        {
            var user = await users.GetByIdAsync(userId, context.RequestAborted);
            if (user is { IsActive: true })
                accessor.SetUser(user.Id, user.UserName, user.DisplayName, user.Email, user.Role, user.IsAssistant);
        }

        await next(context);
    }
}
