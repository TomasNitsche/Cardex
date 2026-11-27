using System.Net.Mail;
using Cardex.Application.Interfaces.Repositories;
using Microsoft.Extensions.Options;

namespace Cardex.Application.Services;

/// <summary>
/// Who may sign in: a person who already has an active account, an address on the bootstrap list, or anybody whose
/// e-mail domain an administrator allowed. A deactivated account never signs in. Also used to check that approvers
/// named on a request will be able to sign in at all.
/// </summary>
public sealed class SignInPolicy(IAllowedDomainRepository domains, IUserRepository users, IOptions<SignInOptions> options)
{
    /// <summary>Trimmed, lower-case, plain address (no display name); null when it is not a usable e-mail address.</summary>
    public static string? NormalizeEmail(string? email)
    {
        var trimmed = email?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > 256) return null;
        if (!MailAddress.TryCreate(trimmed, out var parsed) || !string.Equals(parsed.Address, trimmed, StringComparison.OrdinalIgnoreCase)) return null;
        return trimmed.ToLowerInvariant();
    }

    public static string? DomainOf(string normalizedEmail)
    {
        var at = normalizedEmail.LastIndexOf('@');
        return at > 0 && at < normalizedEmail.Length - 1 ? normalizedEmail[(at + 1)..] : null;
    }

    public bool IsBootstrapAdmin(string normalizedEmail) => options.Value.BootstrapAdmins().Contains(normalizedEmail);

    public async Task<bool> CanSignInAsync(string? email, CancellationToken ct = default) =>
        await GetEligibilityAsync(email, ct) == SignInEligibility.Allowed;

    /// <summary>Why somebody can or cannot sign in — a deactivated account is a different problem from a domain that is not allowed.</summary>
    public async Task<SignInEligibility> GetEligibilityAsync(string? email, CancellationToken ct = default)
    {
        var normalized = NormalizeEmail(email);
        if (normalized is null) return SignInEligibility.NotAllowed;

        var user = await users.GetByEmailAsync(normalized, ct);
        if (user is not null) return user.IsActive ? SignInEligibility.Allowed : SignInEligibility.Deactivated;

        if (IsBootstrapAdmin(normalized)) return SignInEligibility.Allowed;

        var domain = DomainOf(normalized);
        if (domain is null) return SignInEligibility.NotAllowed;
        return (await domains.GetByDomainAsync(domain, ct)) is { IsActive: true } ? SignInEligibility.Allowed : SignInEligibility.NotAllowed;
    }
}

public enum SignInEligibility
{
    Allowed,
    /// <summary>The person has an account, but an administrator deactivated it.</summary>
    Deactivated,
    /// <summary>No account and the e-mail domain is not on the list (or the address is not usable).</summary>
    NotAllowed
}
