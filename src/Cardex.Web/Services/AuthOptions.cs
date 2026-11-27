namespace Cardex.Web.Services;

/// <summary>
/// How people sign in to the web app (section "Auth"). <c>EmailCode</c> (default) = e-mail code through the API, plus
/// Microsoft sign-in for organisation staff when <see cref="Microsoft"/> is enabled; <c>Dev</c> = no sign-in, a user switcher in
/// the top bar — Development only, the app refuses to start otherwise.
/// </summary>
public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public string Mode { get; set; } = "EmailCode";
    /// <summary>How long a sign-in lasts (sliding).</summary>
    public int SessionHours { get; set; } = 8;
    /// <summary>
    /// Send the browser's address to the API for throttling. Turn on only when this app sees real client addresses (a
    /// direct connection, or trusted forwarded headers via Proxy:KnownProxies); behind an unconfigured proxy every
    /// person would look like the same client.
    /// </summary>
    public bool ForwardClientIp { get; set; }

    public MicrosoftAuthOptions Microsoft { get; set; } = new();

    public bool IsDev => string.Equals(Mode, "Dev", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Sign-in with the company Microsoft account (Entra ID, one tenant). Needs an app registration made by IT
/// Off until then. The secret belongs in a secret store, not in a settings file.
/// </summary>
public sealed class MicrosoftAuthOptions
{
    public bool Enabled { get; set; }
    /// <summary>The tenant id of the company — a GUID; anything else (a domain name, "organizations") is refused at startup.</summary>
    public string TenantId { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
}
