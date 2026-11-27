using System.Net.Mail;
using Cardex.Application.Interfaces.Integrations;
using Cardex.Application.Interfaces.Repositories;
using Cardex.Application.Interfaces.Services;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;

namespace Cardex.Application.Services;

/// <summary>
/// Everybody in the company directory may use the application: the first time a known person shows up they get a
/// Requester account automatically. Elevated roles are never derived — an administrator assigns them. People who are not
/// in the directory (e.g. small companies) are added manually in Administration → Users &amp; roles.
/// Whether somebody acts as a supervisor is not stored here either: it derives from requests naming them.
/// </summary>
public sealed class UserProvisioningService(
    IUserRepository users,
    IUserDirectoryClient directory,
    IAuditRepository audit) : IUserProvisioningService
{
    public async Task<AppUser?> EnsureUserAsync(string userName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userName)) return null;
        userName = userName.Trim();

        // An existing account always wins — including a deactivated one (an administrator's decision is respected).
        var existing = await users.GetByUserNameAsync(userName, ct);
        if (existing is not null) return existing;

        var profile = await directory.GetProfileAsync(userName, ct);
        if (profile is null || !MailAddress.TryCreate(profile.Email, out _)) return null;

        // Somebody an administrator already added by hand under another user name must not be duplicated by e-mail.
        var all = await users.ListAsync(ct);
        if (all.Any(u => string.Equals(u.Email, profile.Email.Trim(), StringComparison.OrdinalIgnoreCase))) return null;

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = userName,
            DisplayName = $"{profile.FirstName} {profile.LastName}".Trim() is { Length: > 0 } name ? name : userName,
            Email = profile.Email.Trim(),
            Role = UserRole.Requester,
            IsActive = true
        };
        await users.AddAsync(user, ct);
        await audit.AddAsync(new AuditEntry
        {
            Id = Guid.NewGuid(), RequestId = null, At = DateTime.UtcNow, UserId = user.Id, UserName = user.DisplayName,
            Action = "User created", Detail = $"{user.UserName} (Requester) — added automatically from the company directory"
        }, ct);
        return user;
    }
}
