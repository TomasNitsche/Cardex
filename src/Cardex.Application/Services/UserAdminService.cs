using System.Net.Mail;
using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Repositories;
using Cardex.Application.Interfaces.Security;
using Cardex.Application.Interfaces.Services;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;

namespace Cardex.Application.Services;

/// <summary>Administrator-only management of who may use the application and in which role.</summary>
public sealed class UserAdminService(
    IUserRepository users,
    IAuditRepository audit,
    ICurrentUserAccessor currentUser) : IUserAdminService
{
    public async Task<IReadOnlyList<UserAdminDto>> ListAsync(CancellationToken ct = default)
    {
        RequireAdmin();
        var all = await users.ListAsync(ct);
        return all.OrderByDescending(u => u.IsActive).ThenBy(u => u.DisplayName)
            .Select(u => new UserAdminDto
            {
                Id = u.Id, UserName = u.UserName, DisplayName = u.DisplayName, Email = u.Email, Role = u.Role, IsActive = u.IsActive,
                IsECommerceApprover = u.IsECommerceApprover, IsAssistant = u.IsAssistant, HasMicrosoftIdentity = u.MicrosoftObjectId is not null
            }).ToList();
    }

    public async Task<ServiceResult> CreateAsync(UserAdminInput input, CancellationToken ct = default)
    {
        var admin = RequireAdmin();
        var userName = input.UserName.Trim();
        var errors = Validate(input, userName);
        var all = await users.ListAsync(ct);
        if (all.Any(u => Same(u.UserName, userName))) errors.Add("This user name is already taken.");
        if (all.Any(u => Same(u.Email, input.Email))) errors.Add("This e-mail is already used by another user.");
        if (errors.Count > 0) return ServiceResult.Fail(errors);

        var user = new AppUser
        {
            Id = Guid.NewGuid(), UserName = userName, DisplayName = input.DisplayName.Trim(), Email = input.Email.Trim(),
            Role = input.Role, IsActive = input.IsActive, IsECommerceApprover = input.IsECommerceApprover, IsAssistant = input.IsAssistant
        };
        await users.AddAsync(user, ct);
        await Audit(admin, "User created", $"{user.UserName} ({RolePermissions.Label(user.Role)})", ct);
        return ServiceResult.Ok(user.Id);
    }

    public async Task<ServiceResult> UpdateAsync(Guid id, UserAdminInput input, CancellationToken ct = default)
    {
        var admin = RequireAdmin();
        var user = await users.GetByIdAsync(id, ct);
        if (user is null) return ServiceResult.Fail("User not found.");

        var errors = Validate(input, user.UserName);
        var all = await users.ListAsync(ct);
        if (all.Any(u => u.Id != id && Same(u.Email, input.Email))) errors.Add("This e-mail is already used by another user.");

        // Nobody can lock the application out of administration.
        if (id == admin.UserId && (input.Role != UserRole.Administrator || !input.IsActive))
            errors.Add("You cannot remove your own administrator rights or deactivate yourself — ask another administrator.");
        var adminsAfter = all.Count(u => u.Id == id
            ? input.Role == UserRole.Administrator && input.IsActive
            : u.Role == UserRole.Administrator && u.IsActive);
        if (adminsAfter == 0) errors.Add("There must remain at least one active administrator.");
        if (errors.Count > 0) return ServiceResult.Fail(errors);

        var changes = new List<string>();
        if (user.Role != input.Role) changes.Add($"role {RolePermissions.Label(user.Role)} -> {RolePermissions.Label(input.Role)}");
        if (user.IsActive != input.IsActive) changes.Add(input.IsActive ? "activated" : "deactivated");
        if (user.IsECommerceApprover != input.IsECommerceApprover)
            changes.Add(input.IsECommerceApprover ? "e-commerce approver assigned" : "e-commerce approver removed");
        if (user.IsAssistant != input.IsAssistant)
            changes.Add(input.IsAssistant ? "assistant assigned" : "assistant removed");
        if (!Same(user.Email, input.Email)) changes.Add($"e-mail {user.Email} -> {input.Email.Trim()}");
        if (user.DisplayName != input.DisplayName.Trim()) changes.Add("name changed");

        user.DisplayName = input.DisplayName.Trim();
        user.Email = input.Email.Trim();
        user.Role = input.Role;
        user.IsActive = input.IsActive;
        user.IsECommerceApprover = input.IsECommerceApprover;
        user.IsAssistant = input.IsAssistant;
        await users.UpdateAsync(user, ct);

        if (changes.Count > 0) await Audit(admin, "User changed", $"{user.UserName}: {string.Join("; ", changes)}", ct);
        return ServiceResult.Ok(user.Id);
    }

    public async Task<ServiceResult> UnlinkMicrosoftAsync(Guid id, CancellationToken ct = default)
    {
        var admin = RequireAdmin();
        var user = await users.GetByIdAsync(id, ct);
        if (user is null) return ServiceResult.Fail("User not found.");
        if (user.MicrosoftObjectId is null) return ServiceResult.Fail("This user is not bound to a Microsoft account.");

        await users.UnlinkMicrosoftObjectIdAsync(id, ct);
        await Audit(admin, "Microsoft account unlinked", $"{user.UserName}: the next sign-in with Microsoft binds the account again", ct);
        return ServiceResult.Ok(id);
    }

    private CurrentUserContext RequireAdmin()
    {
        var user = currentUser.GetRequired();
        if (!RolePermissions.CanManageUsers(user.Role)) throw new UnauthorizedAccessException("Administrator access is required.");
        return user;
    }

    private static List<string> Validate(UserAdminInput input, string userName)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(userName)) errors.Add("User name is required.");
        else if (userName.Any(char.IsWhiteSpace)) errors.Add("User name cannot contain spaces.");
        if (string.IsNullOrWhiteSpace(input.DisplayName)) errors.Add("Name is required.");
        if (string.IsNullOrWhiteSpace(input.Email)) errors.Add("E-mail is required.");
        else if (!MailAddress.TryCreate(input.Email, out _)) errors.Add("E-mail is not a valid e-mail address.");
        if (!Enum.IsDefined(input.Role)) errors.Add("Choose a role.");
        return errors;
    }

    private static bool Same(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && string.Equals(a.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

    private Task Audit(CurrentUserContext admin, string action, string detail, CancellationToken ct) =>
        audit.AddAsync(new AuditEntry
        {
            Id = Guid.NewGuid(), RequestId = null, At = DateTime.UtcNow, UserId = admin.UserId, UserName = admin.DisplayName,
            Action = action, Detail = detail
        }, ct);
}
