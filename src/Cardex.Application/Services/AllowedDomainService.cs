using System.Text.RegularExpressions;
using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Repositories;
using Cardex.Application.Interfaces.Security;
using Cardex.Application.Interfaces.Services;
using Cardex.Domain.Entities;

namespace Cardex.Application.Services;

/// <summary>Administrator-only list of the company e-mail domains whose people may sign in.</summary>
public sealed partial class AllowedDomainService(
    IAllowedDomainRepository domains,
    IAuditRepository audit,
    ICurrentUserAccessor currentUser) : IAllowedDomainService
{
    public async Task<IReadOnlyList<AllowedDomainDto>> ListAsync(CancellationToken ct = default)
    {
        RequireAdmin();
        return (await domains.ListAsync(ct)).OrderByDescending(d => d.IsActive).ThenBy(d => d.Domain)
            .Select(d => new AllowedDomainDto { Id = d.Id, Domain = d.Domain, CompanyName = d.CompanyName, IsActive = d.IsActive }).ToList();
    }

    public async Task<ServiceResult> CreateAsync(AllowedDomainInput input, CancellationToken ct = default)
    {
        var admin = RequireAdmin();
        var domain = Normalize(input.Domain);
        var errors = Validate(domain, input);
        if (errors.Count == 0 && await domains.GetByDomainAsync(domain, ct) is not null) errors.Add("This domain is already on the list.");
        if (errors.Count > 0) return ServiceResult.Fail(errors);

        var entity = new AllowedDomain { Id = Guid.NewGuid(), Domain = domain, CompanyName = input.CompanyName.Trim(), IsActive = input.IsActive };
        await domains.AddAsync(entity, ct);
        await Audit(admin, "Allowed domain added", $"{entity.Domain} ({entity.CompanyName})", ct);
        return ServiceResult.Ok(entity.Id);
    }

    public async Task<ServiceResult> UpdateAsync(Guid id, AllowedDomainInput input, CancellationToken ct = default)
    {
        var admin = RequireAdmin();
        var entity = await domains.GetByIdAsync(id, ct);
        if (entity is null) return ServiceResult.Fail("Domain not found.");

        var errors = Validate(entity.Domain, input);
        if (errors.Count > 0) return ServiceResult.Fail(errors);

        var changes = new List<string>();
        if (entity.CompanyName != input.CompanyName.Trim()) changes.Add("company name changed");
        if (entity.IsActive != input.IsActive) changes.Add(input.IsActive ? "activated" : "deactivated");

        entity.CompanyName = input.CompanyName.Trim();
        entity.IsActive = input.IsActive;
        await domains.UpdateAsync(entity, ct);
        if (changes.Count > 0) await Audit(admin, "Allowed domain changed", $"{entity.Domain}: {string.Join("; ", changes)}", ct);
        return ServiceResult.Ok(entity.Id);
    }

    private CurrentUserContext RequireAdmin()
    {
        var user = currentUser.GetRequired();
        if (!RolePermissions.CanManageAllowedDomains(user.Role)) throw new UnauthorizedAccessException("Administrator access is required.");
        return user;
    }

    /// <summary>"@Club.EXAMPLE " becomes "club.example".</summary>
    internal static string Normalize(string? domain) => (domain ?? "").Trim().TrimStart('@').ToLowerInvariant();

    private static List<string> Validate(string domain, AllowedDomainInput input)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(domain)) errors.Add("Domain is required.");
        else if (!DomainPattern().IsMatch(domain)) errors.Add("Domain is not valid — enter it like club.example (no @, no spaces, no address).");
        if (string.IsNullOrWhiteSpace(input.CompanyName)) errors.Add("Company name is required.");
        else if (input.CompanyName.Trim().Length > 256) errors.Add("Company name is too long.");
        return errors;
    }

    [GeneratedRegex(@"^(?=.{1,255}$)([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}$")]
    private static partial Regex DomainPattern();

    private Task Audit(CurrentUserContext admin, string action, string detail, CancellationToken ct) =>
        audit.AddAsync(new AuditEntry
        {
            Id = Guid.NewGuid(), RequestId = null, At = DateTime.UtcNow, UserId = admin.UserId, UserName = admin.DisplayName,
            Action = action, Detail = detail
        }, ct);
}
