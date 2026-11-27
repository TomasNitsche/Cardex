using Cardex.Application.DTOs;
using Cardex.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components;
using Radzen;

namespace Cardex.Web.Components.Pages;

/// <summary>
/// Sign-in: with the company Microsoft account (organisation staff, when enabled) or by e-mail code (everybody else). For a code the
/// API decides; this page only turns success into a cookie.
/// </summary>
public partial class SignIn
{
    private const string Generic = "The code is not valid or has expired. Ask for a new one.";

    [CascadingParameter] private HttpContext HttpContext { get; set; } = default!;
    [Inject] private CardexApiClient Api { get; set; } = null!;
    [Inject] private AuthOptions Auth { get; set; } = null!;
    [Inject] private NavigationManager Nav { get; set; } = null!;

    [SupplyParameterFromQuery] private string? ReturnUrl { get; set; }
    /// <summary>"code" = stay on this page even if this browser used Microsoft before.</summary>
    [SupplyParameterFromQuery] private string? Method { get; set; }
    [SupplyParameterFromQuery] private string? Error { get; set; }
    [SupplyParameterFromQuery(Name = "signedout")] private string? SignedOut { get; set; }
    [SupplyParameterFromForm(FormName = "request-code")] private RequestModel Request { get; set; } = new();
    [SupplyParameterFromForm(FormName = "verify-code")] private VerifyModel Verify { get; set; } = new();

    private bool _codeSent;
    private string _email = "";
    private string? _message;
    private AlertStyle _messageStyle = AlertStyle.Info;

    private bool MicrosoftEnabled => !Auth.IsDev && Auth.Microsoft.Enabled;

    private string MicrosoftPath => string.IsNullOrEmpty(ReturnUrl) ? "/signin/microsoft" : $"/signin/microsoft?returnUrl={Uri.EscapeDataString(ReturnUrl)}";

    // "Use another address" simply reloads the page (keeping where the person wanted to go).
    private string SignInPath => string.IsNullOrEmpty(ReturnUrl) ? "/signin?method=code" : $"/signin?method=code&returnUrl={Uri.EscapeDataString(ReturnUrl)}";

    protected override void OnInitialized()
    {
        // Somebody already signed in has nothing to do here; the Dev mode has no sign-in at all.
        if (Auth.IsDev || HttpContext.User.Identity?.IsAuthenticated == true)
        {
            Nav.NavigateTo(SignInCookie.SafeReturnUrl(ReturnUrl), replace: true);
            return;
        }

        // The form that is posted has to exist when the page is rendered for the post, so the code form must already be
        // shown while its own submission is processed (otherwise the framework finds no form of that name).
        if (HttpContext.Request.HasFormContentType && HttpContext.Request.Form["_handler"] == "verify-code")
        {
            _codeSent = true;
            _email = Verify.Email?.Trim() ?? "";
            return;
        }

        if (Error == "microsoft")
            Fail("Signing in with Microsoft did not work for this account. Use an e-mail code instead, or ask the application administrators.");
        else if (SignedOut is not null)
            _message = "You have been signed out.";

        // A browser that signed in with Microsoft goes there again by itself — unless the person just signed out or chose a code.
        if (MicrosoftEnabled && HttpContext.Request.Method == HttpMethods.Get && Error is null && SignedOut is null && Method != "code"
            && HttpContext.Request.Cookies[SignInConstants.MethodCookie] == "microsoft")
            Nav.NavigateTo(MicrosoftPath, forceLoad: true);
    }

    private async Task RequestCodeAsync()
    {
        _email = Request.Email?.Trim() ?? "";
        try
        {
            var response = await Api.RequestSignInCodeAsync(new SignInCodeRequest { Email = _email, ClientIp = ClientIp() });
            if (response.Throttled)
            {
                Fail("Too many requests. Please wait a few minutes and try again.");
                return;
            }
            // The same text whether or not the address may use Cardex: nothing here reveals which addresses are allowed.
            _codeSent = true;
        }
        catch (HttpRequestException)
        {
            Fail("Sign-in is not available right now. Please try again later.");
        }
    }

    private async Task VerifyCodeAsync()
    {
        _email = Verify.Email?.Trim() ?? "";
        _codeSent = true;
        try
        {
            var result = await Api.VerifySignInCodeAsync(new SignInVerifyRequest { Email = _email, Code = Verify.Code?.Trim() ?? "", ClientIp = ClientIp() });
            if (!result.Success)
            {
                Fail(Generic);
                return;
            }

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, SignInCookie.CreatePrincipal(result));
            Nav.NavigateTo(SignInCookie.SafeReturnUrl(ReturnUrl), forceLoad: true);
        }
        catch (HttpRequestException)
        {
            Fail("Sign-in is not available right now. Please try again later.");
        }
    }

    private void Fail(string message)
    {
        _message = message;
        _messageStyle = AlertStyle.Danger;
    }

    private string? ClientIp() => Auth.ForwardClientIp ? HttpContext.Connection.RemoteIpAddress?.ToString() : null;

    private sealed class RequestModel
    {
        public string? Email { get; set; }
    }

    private sealed class VerifyModel
    {
        public string? Email { get; set; }
        public string? Code { get; set; }
    }
}
