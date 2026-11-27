using System.Security.Claims;
using Cardex.Application.Services;

namespace Cardex.Application;

/// <summary>
/// What CARDEX takes from a Microsoft (Entra ID) identity token. Microsoft says that the e-mail claims are neither verified
/// nor stable, so they are only a way to find the account at the first sign-in: the person is then recognised by the object
/// id (<c>oid</c>) of the single company tenant, and guests of that tenant are not accepted.
/// </summary>
public static class MicrosoftIdentity
{
    private const string OidLong = "http://schemas.microsoft.com/identity/claims/objectidentifier";
    private const string TidLong = "http://schemas.microsoft.com/identity/claims/tenantid";

    /// <summary>
    /// The address from the <c>email</c> claim, normalised — or null. There is deliberately no fall-back to the sign-in name
    /// (UPN): it often differs from the mailbox address, and a guess would give the person a second, empty account.
    /// </summary>
    public static string? EmailFrom(IEnumerable<Claim> claims) =>
        claims.Where(c => c.Type is "email" or ClaimTypes.Email)
            .Select(c => SignInPolicy.NormalizeEmail(c.Value))
            .FirstOrDefault(e => e is not null);

    /// <summary>The immutable object id of the person in the tenant (lower-case GUID text), or null.</summary>
    public static string? ObjectIdFrom(IEnumerable<Claim> claims) => GuidClaim(claims, "oid", OidLong);

    public static string? TenantIdFrom(IEnumerable<Claim> claims) => GuidClaim(claims, "tid", TidLong);

    /// <summary>
    /// The token must come from the one configured tenant. The configured value has to be a tenant id (a GUID); anything else
    /// — "organizations", a domain name — never matches, so a wrong setting cannot let other tenants in.
    /// </summary>
    public static bool TenantMatches(string configuredTenant, IEnumerable<Claim> claims) =>
        Guid.TryParse(configuredTenant, out var expected) && Guid.TryParse(TenantIdFrom(claims), out var actual) && actual == expected;

    /// <summary>
    /// A guest (B2B) of the tenant, not a member. Recognised by the <c>acct</c> claim (1 = guest, an optional claim IT can add),
    /// by the "#EXT#" mark of guest sign-in names, or by an identity provider other than the tenant itself (<c>idp</c> differs
    /// from <c>iss</c>).
    /// </summary>
    public static bool IsGuest(IEnumerable<Claim> claims)
    {
        var all = claims.ToList();
        if (all.Any(c => c.Type == "acct" && c.Value == "1")) return true;
        if (all.Any(c => c.Type is "preferred_username" or "upn" or "email" or ClaimTypes.Upn or ClaimTypes.Email
                         && c.Value.Contains("#EXT#", StringComparison.OrdinalIgnoreCase))) return true;
        var idp = all.FirstOrDefault(c => c.Type == "idp")?.Value;
        var iss = all.FirstOrDefault(c => c.Type == "iss")?.Value;
        return !string.IsNullOrEmpty(idp) && !string.Equals(idp, iss, StringComparison.OrdinalIgnoreCase);
    }

    private static string? GuidClaim(IEnumerable<Claim> claims, params string[] types) =>
        claims.Where(c => types.Contains(c.Type)).Select(c => Guid.TryParse(c.Value, out var g) ? g.ToString() : null).FirstOrDefault(v => v is not null);
}
