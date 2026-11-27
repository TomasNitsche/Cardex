using System.Security.Claims;
using Cardex.Application;
using Cardex.Application.DTOs;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Cardex.Web.Services;

/// <summary>Names shared by the sign-in page, the endpoints and the Microsoft handler.</summary>
public static class SignInConstants
{
    public const string MicrosoftScheme = "Microsoft";
    public const string MicrosoftCallbackPath = "/signin-microsoft";
    /// <summary>Remembers that this browser signed in with Microsoft, so the sign-in page can go there by itself next time.</summary>
    public const string MethodCookie = "Cardex.SignInMethod";
}

/// <summary>The sign-in cookie holds only who the person is; roles come from the API on every call.</summary>
public static class SignInCookie
{
    public static ClaimsPrincipal CreatePrincipal(SignInVerifyResponse person) =>
        new(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, person.UserId.ToString()),
            new Claim(ClaimTypes.Name, person.DisplayName),
            new Claim(ClaimTypes.Email, person.Email)
        ], CookieAuthenticationDefaults.AuthenticationScheme));

    /// <summary>Only a path of this application, never another site (open-redirect protection).</summary>
    public static string SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && returnUrl.StartsWith('/') && !returnUrl.StartsWith("//") && !returnUrl.StartsWith("/\\") ? returnUrl : "/";
}

/// <summary>
/// Sign-in with Microsoft (OpenID Connect, authorization code with PKCE, one tenant). Microsoft proves who the person is;
/// the API decides whether that person may use CARDEX (same policy as for a code) and the result replaces the Microsoft
/// identity in the sign-in cookie, so nothing of the Microsoft token is kept.
/// </summary>
public static class MicrosoftSignIn
{
    public static void Configure(OpenIdConnectOptions options, MicrosoftAuthOptions microsoft)
    {
        options.Authority = $"https://login.microsoftonline.com/{microsoft.TenantId}/v2.0";
        options.ClientId = microsoft.ClientId;
        options.ClientSecret = microsoft.ClientSecret;
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.UsePkce = true;
        options.CallbackPath = SignInConstants.MicrosoftCallbackPath;
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.MapInboundClaims = false;
        options.SaveTokens = false;
        options.GetClaimsFromUserInfoEndpoint = false;
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");

        options.Events = new OpenIdConnectEvents
        {
            OnTokenValidated = async context =>
            {
                var claims = context.Principal?.Claims.ToList() ?? [];

                // Only members of the one company tenant, recognised by their immutable object id. Guests of the tenant are not
                // accepted, and the e-mail claim (which Microsoft does not verify) only helps to find the account the first time.
                var objectId = MicrosoftIdentity.ObjectIdFrom(claims);
                var tenantId = MicrosoftIdentity.TenantIdFrom(claims);
                if (!MicrosoftIdentity.TenantMatches(microsoft.TenantId, claims) || MicrosoftIdentity.IsGuest(claims)
                    || objectId is null || tenantId is null || MicrosoftIdentity.EmailFrom(claims) is not { } email)
                {
                    context.Fail("The identity is not a member of the company tenant, or the token carries no object id or e-mail address.");
                    return;
                }

                // Only the API knows who may use CARDEX; it also creates the account at the first sign-in.
                var api = context.HttpContext.RequestServices.GetRequiredService<CardexApiClient>();
                var person = await api.SignInWithMicrosoftAsync(
                    new SignInVerifiedRequest { Email = email, ObjectId = objectId, TenantId = tenantId }, context.HttpContext.RequestAborted);
                if (!person.Success)
                {
                    context.Fail("The person may not use the application.");
                    return;
                }

                context.Principal = SignInCookie.CreatePrincipal(person);
                context.HttpContext.Response.Cookies.Append(SignInConstants.MethodCookie, "microsoft", new CookieOptions
                {
                    HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = context.HttpContext.Request.IsHttps, MaxAge = TimeSpan.FromDays(365)
                });
            },
            // Whatever went wrong, the person is told the same and can use an e-mail code instead.
            OnRemoteFailure = context =>
            {
                context.Response.Redirect("/signin?error=microsoft&method=code");
                context.HandleResponse();
                return Task.CompletedTask;
            }
        };
    }
}
