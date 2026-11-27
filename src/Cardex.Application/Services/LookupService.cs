using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Integrations;
using Cardex.Application.Interfaces.Repositories;
using Cardex.Application.Interfaces.Security;
using Cardex.Application.Interfaces.Services;

namespace Cardex.Application.Services;

public sealed class LookupService(
    IClubRegistryClient clubRegistry,
    IUserDirectoryClient directory,
    IUserRepository users,
    ICardRequestRepository requests,
    IAuditRepository audit,
    ICurrentUserAccessor currentUser,
    RequestAccessService access) : ILookupService
{
    public Task<IReadOnlyList<CompanyDto>> GetCompaniesAsync(CancellationToken ct = default) =>
        clubRegistry.GetCompaniesAsync(ct);

    public Task<IReadOnlyList<BankAccountDto>> GetAccountsAsync(string companyCode, bool cardAccountsOnly, CancellationToken ct = default) =>
        clubRegistry.GetAccountsAsync(companyCode, cardAccountsOnly, ct);

    public IReadOnlyList<CardTypeDto> GetCardTypes() =>
        CardTypeCatalog.All.Select(t => new CardTypeDto(t.Code, t.Name, t.MaxTotalLimit, t.DefaultCash, t.DefaultNonCash, t.DefaultTotal)).ToList();

    public async Task<HolderProfileDto> GetMyProfileAsync(CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var profile = await directory.GetProfileAsync(user.UserName, ct) ?? new HolderProfileDto { Email = user.Email };

        // The directory may not name an e-commerce approver (e.g. small companies): fall back to one assigned in Administration.
        if (string.IsNullOrWhiteSpace(profile.HeadApproverEmail))
        {
            var approver = (await users.ListAsync(ct))
                .Where(u => u.IsActive && u.IsECommerceApprover && !Same(u.Email, user.Email))
                .OrderBy(u => u.DisplayName).FirstOrDefault();
            if (approver is not null) profile.HeadApproverEmail = approver.Email;
        }
        return profile;
    }

    public async Task<CurrentUserDto> GetMeAsync(CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var pending = await requests.ListPendingForApproverAsync(user.Email, ct);

        // Approver functions are not roles: they exist because requests name the person.
        var named = await requests.ListNamedAsApproverAsync(user.Email, ct);
        var functions = new List<string>();
        if (named.Any(r => !r.NoApproverNeeded && Same(r.SupervisorEmail, user.Email))) functions.Add("Approver");
        var assigned = (await users.GetByIdAsync(user.UserId, ct))?.IsECommerceApprover == true;
        if (assigned || named.Any(r => r.ECommerce && Same(r.HeadApproverEmail, user.Email))) functions.Add("E-commerce approver");
        if (user.IsAssistant) functions.Add("Assistant");

        return new CurrentUserDto
        {
            Id = user.UserId,
            UserName = user.UserName,
            DisplayName = user.DisplayName,
            Email = user.Email,
            Role = user.Role.ToString(),
            PendingApprovals = pending.Count(r => access.CanApprove(user, r)),
            IsAssistant = user.IsAssistant,
            HasApprovalHistory = (await audit.ListDecisionsByUserAsync(user.UserId, ct)).Count > 0,
            Functions = functions,
            Title = string.Join(" · ", new[] { RolePermissions.Label(user.Role) }.Concat(functions))
        };
    }

    private static bool Same(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && string.Equals(a.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
}
