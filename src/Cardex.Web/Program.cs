using System.Net.Http.Headers;
using Cardex.Web.Components;
using Cardex.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using Radzen;

var builder = WebApplication.CreateBuilder(args);

var auth = builder.Configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>() ?? new AuthOptions();
if (!string.Equals(auth.Mode, "Dev", StringComparison.OrdinalIgnoreCase) && !string.Equals(auth.Mode, "EmailCode", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException($"Unknown Auth:Mode '{auth.Mode}'. Use 'EmailCode' or 'Dev'.");
if (auth.IsDev && !builder.Environment.IsDevelopment())
    throw new InvalidOperationException("Auth:Mode=Dev (no sign-in, user switcher) is allowed in Development only.");
var apiKey = builder.Configuration["Api:SharedKey"];
if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(apiKey))
    throw new InvalidOperationException("Api:SharedKey is required outside Development (the API accepts only calls that carry it).");

// Dev mode: the active user is taken from DevUsers[ActiveDevUser] (no sign-in).
if (auth.IsDev)
{
    var activeKey = builder.Configuration["ActiveDevUser"];
    var section = string.IsNullOrWhiteSpace(activeKey) ? null : builder.Configuration.GetSection($"DevUsers:{activeKey}");
    if (section is not null && section.Exists())
    {
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["CurrentUser:UserId"] = section["UserId"],
            ["CurrentUser:UserName"] = section["UserName"],
            ["CurrentUser:DisplayName"] = section["DisplayName"],
            ["CurrentUser:Role"] = section["Role"],
            ["CurrentUser:Initials"] = section["Initials"]
        });
    }
}

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddRadzenComponents();
builder.Services.AddSingleton(auth);
builder.Services.Configure<CurrentUserOptions>(builder.Configuration.GetSection("CurrentUser"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<CurrentUserOptions>>().Value);
builder.Services.AddScoped<WebUserAccessor>();
builder.Services.AddSingleton<DevUserSwitcher>();

// Sign-in is a cookie issued by the sign-in page after the API verified the e-mail code. No role is stored in the cookie:
// roles come from the API on every call, so a changed role or a deactivated user takes effect at once.
var authentication = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "Cardex.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.LoginPath = "/signin";
        options.ExpireTimeSpan = TimeSpan.FromHours(auth.SessionHours);
        options.SlidingExpiration = true;
    });

// Sign-in with the company Microsoft account (organisation staff). Off until IT has made the app registration.
if (!auth.IsDev && auth.Microsoft.Enabled)
{
    var microsoft = auth.Microsoft;
    if (!Guid.TryParse(microsoft.TenantId, out _))
        throw new InvalidOperationException("Auth:Microsoft:TenantId has to be the tenant id (a GUID) of the company, not a domain name or a generic value like \"organizations\".");
    if (string.IsNullOrWhiteSpace(microsoft.ClientId) || string.IsNullOrWhiteSpace(microsoft.ClientSecret))
        throw new InvalidOperationException("Auth:Microsoft:Enabled needs Auth:Microsoft:ClientId and ClientSecret.");
    authentication.AddOpenIdConnect(SignInConstants.MicrosoftScheme, options => MicrosoftSignIn.Configure(options, microsoft));
}
builder.Services.AddAuthorization(options =>
{
    // Everything needs a signed-in person except what is marked [AllowAnonymous] (the sign-in page, error pages).
    if (!auth.IsDev) options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});
builder.Services.AddCascadingAuthenticationState();

var knownProxies = builder.Configuration.GetSection("Proxy:KnownProxies").Get<string[]>() ?? [];
if (knownProxies.Length > 0)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        foreach (var proxy in knownProxies) options.KnownProxies.Add(System.Net.IPAddress.Parse(proxy));
    });
}

var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5380/";
builder.Services.AddHttpClient<CardexApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
}).AddHttpMessageHandler(() => new ApiKeyDelegatingHandler(apiKey));

var app = builder.Build();

if (knownProxies.Length > 0) app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets().AllowAnonymous();

// Signing out is a plain link (a GET): it only ends the person's own session, so forging it is a nuisance at most.
// "signedout" keeps the sign-in page from sending the person straight back through Microsoft.
app.MapGet("/signout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/signin?signedout=1");
}).AllowAnonymous();

if (!auth.IsDev && auth.Microsoft.Enabled)
{
    // Sends the browser to Microsoft; the way back is /signin-microsoft, handled by the OpenID Connect handler.
    app.MapGet("/signin/microsoft", (string? returnUrl) =>
        Results.Challenge(new AuthenticationProperties { RedirectUri = SignInCookie.SafeReturnUrl(returnUrl) }, [SignInConstants.MicrosoftScheme])).AllowAnonymous();
}

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
