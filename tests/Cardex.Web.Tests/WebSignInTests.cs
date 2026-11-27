using System.Security.Claims;
using Cardex.Application.DTOs;
using Cardex.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;

namespace Cardex.Web.Tests;

/// <summary>The small pieces of the web app that decide who is acting and where a person may be sent.</summary>
public sealed class WebSignInTests
{
    // ── Where the sign-in may send the person (open-redirect protection) ──

    [Theory]
    [InlineData("/", "/")]
    [InlineData("/approvals", "/approvals")]
    [InlineData("/requests/5b865aa0-077a-4cd0-89ec-43eb368d4441", "/requests/5b865aa0-077a-4cd0-89ec-43eb368d4441")]
    [InlineData("/requests/new?type=1", "/requests/new?type=1")]
    public void A_path_of_this_application_is_kept(string returnUrl, string expected) =>
        Assert.Equal(expected, SignInCookie.SafeReturnUrl(returnUrl));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("approvals")]
    [InlineData("https://evil.example/")]
    [InlineData("http://evil.example")]
    [InlineData("//evil.example")]
    [InlineData("/\\evil.example")]
    [InlineData("javascript:alert(1)")]
    public void Anything_else_goes_to_the_start_page(string? returnUrl) =>
        Assert.Equal("/", SignInCookie.SafeReturnUrl(returnUrl));

    // ── The sign-in cookie holds who the person is, nothing else ──

    [Fact]
    public void The_cookie_principal_has_the_id_name_and_address_and_no_role()
    {
        var id = Guid.NewGuid();

        var principal = SignInCookie.CreatePrincipal(new SignInVerifyResponse { Success = true, UserId = id, DisplayName = "Eva Nova", Email = "eva.nova@cardex.test" });

        Assert.True(principal.Identity!.IsAuthenticated);
        Assert.Equal(CookieAuthenticationDefaults.AuthenticationScheme, principal.Identity.AuthenticationType);
        Assert.Equal(id.ToString(), principal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal("Eva Nova", principal.FindFirstValue(ClaimTypes.Name));
        Assert.Equal("eva.nova@cardex.test", principal.FindFirstValue(ClaimTypes.Email));
        Assert.Null(principal.FindFirst(ClaimTypes.Role)); // roles come from the API on every call
        Assert.Equal(3, principal.Claims.Count());
    }

    // ── Who is acting ──

    private static WebUserAccessor Accessor(AuthOptions auth, CurrentUserOptions? dev, AuthenticationStateProvider provider) =>
        new(auth, dev ?? new CurrentUserOptions(), provider);

    [Fact]
    public void In_Dev_mode_the_user_is_the_switchers_user_and_otherwise_nobody()
    {
        var id = Guid.NewGuid();
        var auth = new AuthOptions { Mode = "Dev" };

        Assert.Equal(id, Accessor(auth, new CurrentUserOptions { UserId = id }, new FakeState(null)).UserId);
        Assert.Null(Accessor(auth, new CurrentUserOptions(), new FakeState(null)).UserId);
    }

    [Fact]
    public void When_signed_in_the_user_is_the_id_in_the_cookie()
    {
        var id = Guid.NewGuid();
        var user = SignInCookie.CreatePrincipal(new SignInVerifyResponse { Success = true, UserId = id, DisplayName = "Eva", Email = "eva@cardex.test" });

        Assert.Equal(id, Accessor(new AuthOptions(), null, new FakeState(user)).UserId);
    }

    [Fact]
    public void A_signed_out_visitor_a_broken_id_and_a_state_that_is_not_there_yet_give_nobody()
    {
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        var broken = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "not-a-guid")], "x"));

        Assert.Null(Accessor(new AuthOptions(), null, new FakeState(anonymous)).UserId);
        Assert.Null(Accessor(new AuthOptions(), null, new FakeState(broken)).UserId);
        // Outside a circuit or a rendered page (for example in the Microsoft callback) the provider has no state and throws.
        Assert.Null(Accessor(new AuthOptions(), null, new FakeState(null, throws: true)).UserId);
    }

    // ── The call to the API carries the key and the user ──

    [Fact]
    public async Task The_shared_key_is_added_to_every_call_when_it_is_configured()
    {
        var withKey = await Send(new ApiKeyDelegatingHandler("secret"));
        var withoutKey = await Send(new ApiKeyDelegatingHandler(""));

        Assert.Equal("secret", Assert.Single(withKey.Headers.GetValues(ApiKeyDelegatingHandler.ApiKeyHeader)));
        Assert.False(withoutKey.Headers.Contains(ApiKeyDelegatingHandler.ApiKeyHeader));
    }

    [Fact]
    public void The_api_client_identifies_the_signed_in_person_once_when_it_is_created()
    {
        var id = Guid.NewGuid();
        var user = SignInCookie.CreatePrincipal(new SignInVerifyResponse { Success = true, UserId = id, DisplayName = "Eva", Email = "eva@cardex.test" });

        var http = new HttpClient { BaseAddress = new Uri("http://api.test/") };
        _ = new CardexApiClient(http, Accessor(new AuthOptions(), null, new FakeState(user)));
        var signedOut = new HttpClient { BaseAddress = new Uri("http://api.test/") };
        _ = new CardexApiClient(signedOut, Accessor(new AuthOptions(), null, new FakeState(new ClaimsPrincipal(new ClaimsIdentity()))));

        Assert.Equal(id.ToString(), Assert.Single(http.DefaultRequestHeaders.GetValues(CardexApiClient.UserIdHeader)));
        Assert.False(signedOut.DefaultRequestHeaders.Contains(CardexApiClient.UserIdHeader));
    }

    [Fact]
    public void Microsoft_sign_in_is_off_and_the_default_is_the_e_mail_code()
    {
        var options = new AuthOptions();

        Assert.Equal("EmailCode", options.Mode);
        Assert.False(options.IsDev);
        Assert.False(options.Microsoft.Enabled);
        Assert.Equal(8, options.SessionHours);
        Assert.False(options.ForwardClientIp);
        Assert.True(new AuthOptions { Mode = "dev" }.IsDev); // not case-sensitive
    }

    private static async Task<HttpRequestMessage> Send(DelegatingHandler handler)
    {
        var capture = new CaptureHandler();
        handler.InnerHandler = capture;
        using var invoker = new HttpMessageInvoker(handler);
        await invoker.SendAsync(new HttpRequestMessage(HttpMethod.Get, "http://api.test/api/x"), CancellationToken.None);
        return capture.Request!;
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private sealed class FakeState(ClaimsPrincipal? user, bool throws = false) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            throws || user is null
                ? throw new InvalidOperationException("GetAuthenticationStateAsync was called before SetAuthenticationState.")
                : Task.FromResult(new AuthenticationState(user));
    }
}
