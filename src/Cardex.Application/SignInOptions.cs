namespace Cardex.Application;

/// <summary>Settings of the e-mail code sign-in (section "SignIn").</summary>
public sealed class SignInOptions
{
    public const string SectionName = "SignIn";

    /// <summary>Secret mixed into the stored code hashes. Required outside Development.</summary>
    public string CodePepper { get; set; } = "";
    public int CodeLifetimeMinutes { get; set; } = 10;
    public int MaxAttemptsPerCode { get; set; } = 5;
    /// <summary>Codes (requests) per address within <see cref="ThrottleWindowMinutes"/>.</summary>
    public int MaxRequestsPerAddress { get; set; } = 5;
    /// <summary>Requests per client address within <see cref="ThrottleWindowMinutes"/>.</summary>
    public int MaxRequestsPerIp { get; set; } = 20;
    public int ThrottleWindowMinutes { get; set; } = 15;
    /// <summary>How long a sign-in lasts (sliding).</summary>
    public int SessionHours { get; set; } = 8;
    /// <summary>These addresses may always sign in and are created as administrators (so the very first administrator exists). Comma-separated.</summary>
    public string BootstrapAdminEmails { get; set; } = "";

    /// <summary>Accept sign-ins that the web app reports as verified by Microsoft. Off by default; needs <see cref="MicrosoftTenantId"/>.</summary>
    public bool MicrosoftEnabled { get; set; }
    /// <summary>The company tenant id (a GUID) the verified identities must come from.</summary>
    public string MicrosoftTenantId { get; set; } = "";

    public IReadOnlySet<string> BootstrapAdmins() =>
        BootstrapAdminEmails.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(e => e.ToLowerInvariant()).ToHashSet();
}
