namespace Cardex.Application.DTOs;

public sealed class SignInCodeRequest
{
    public string Email { get; set; } = "";
    /// <summary>The address of the browser, as seen by the web app (used for throttling only).</summary>
    public string? ClientIp { get; set; }
}

/// <summary>The answer never says whether the address is allowed — only whether the caller sent too many requests.</summary>
public sealed class SignInCodeResponse
{
    public bool Throttled { get; set; }
}

public sealed class SignInVerifyRequest
{
    public string Email { get; set; } = "";
    public string Code { get; set; } = "";
    public string? ClientIp { get; set; }
}

public sealed class SignInVerifyResponse
{
    public bool Success { get; set; }
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
}

/// <summary>The web app tells the API that Microsoft has verified this identity (single tenant, members only).</summary>
public sealed class SignInVerifiedRequest
{
    /// <summary>The address from the token (used to find the account at the first sign-in only).</summary>
    public string Email { get; set; } = "";
    /// <summary>The person's immutable object id in the tenant — what identifies them from the first sign-in on.</summary>
    public string ObjectId { get; set; } = "";
    public string TenantId { get; set; } = "";
}
