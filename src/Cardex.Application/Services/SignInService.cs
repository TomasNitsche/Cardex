using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Integrations;
using Cardex.Application.Interfaces.Repositories;
using Cardex.Application.Interfaces.Services;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cardex.Application.Services;

/// <summary>
/// Sign-in by e-mail code. A code is 6 random digits, valid for a few minutes, usable once, with a limited number of
/// attempts; only its HMAC is stored. Every answer is the same whether or not the address is allowed, and requests are
/// throttled per address and per client. The code is never logged and never put into the subject.
/// </summary>
public sealed class SignInService(
    ISignInCodeRepository codes,
    SignInPolicy policy,
    IUserRepository users,
    IAuditRepository audit,
    IMailSender mail,
    IOptions<SignInOptions> options,
    TimeProvider time,
    ILogger<SignInService> logger) : ISignInService
{
    private readonly SignInOptions _options = options.Value;

    public async Task<SignInCodeResponse> RequestCodeAsync(SignInCodeRequest request, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var email = SignInPolicy.NormalizeEmail(request.Email);
        var ip = string.IsNullOrWhiteSpace(request.ClientIp) ? null : request.ClientIp.Trim();
        var key = email ?? "(invalid)";

        await codes.DeleteCreatedBeforeAsync(now.AddDays(-1), ct);

        var since = now.AddMinutes(-_options.ThrottleWindowMinutes);
        if (await codes.CountByEmailSinceAsync(key, since, ct) >= _options.MaxRequestsPerAddress
            || (ip is not null && await codes.CountByIpSinceAsync(ip, since, ct) >= _options.MaxRequestsPerIp))
            return new SignInCodeResponse { Throttled = true };

        var allowed = email is not null && await policy.CanSignInAsync(email, ct);
        var record = new SignInCode { Id = Guid.NewGuid(), Email = key, CreatedAt = now, ExpiresAt = now, RequestIp = ip };

        if (!allowed)
        {
            // Recorded (for throttling) but without a code: nothing is sent and nothing can be verified.
            await codes.AddAsync(record, ct);
            return new SignInCodeResponse();
        }

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        record.CodeHash = Hash(email!, code);
        record.ExpiresAt = now.AddMinutes(_options.CodeLifetimeMinutes);
        await codes.InvalidateUsableAsync(email!, now, ct);
        await codes.AddAsync(record, ct);

        try
        {
            await mail.SendAsync(new MailMessage(
                [email!], [],
                "CARDEX sign-in code",
                $"<p>Your CARDEX sign-in code is:</p><p style=\"font-size:24px;letter-spacing:4px\"><strong>{code}</strong></p>" +
                $"<p>It is valid for {_options.CodeLifetimeMinutes} minutes and can be used once. If you did not ask for it, ignore this e-mail.</p>",
                []), ct);
            await Audit(null, email!, "Sign-in code requested", "e-mail code", now, ct);
        }
        catch (Exception ex)
        {
            // The answer stays the same (no oracle); the person asks again. The code is not part of the log.
            logger.LogError(ex, "The sign-in e-mail could not be sent.");
        }

        return new SignInCodeResponse();
    }

    public async Task<SignInVerifyResponse> VerifyCodeAsync(SignInVerifyRequest request, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var email = SignInPolicy.NormalizeEmail(request.Email);
        var code = (request.Code ?? "").Trim();
        if (email is null || code.Length != 6 || !code.All(char.IsAsciiDigit)) return Failed();

        var record = await codes.GetLatestUsableAsync(email, now, ct);
        if (record is null || record.CodeHash is null || record.Attempts >= _options.MaxAttemptsPerCode) return Failed();

        // The attempt is counted first and atomically, so it cannot be repeated for free and parallel attempts cannot hide each other.
        if (!await codes.TryRegisterAttemptAsync(record.Id, _options.MaxAttemptsPerCode, ct)) return Failed();

        var expected = Convert.FromHexString(record.CodeHash);
        var actual = Convert.FromHexString(Hash(email, code));
        if (!CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            await Audit(null, email, "Sign-in failed", "wrong code", now, ct);
            return Failed();
        }

        // A code works once: of two parallel requests with the right code only one gets here.
        if (!await codes.TryConsumeAsync(record.Id, now, ct)) return Failed();

        return await CompleteSignInAsync(email, "e-mail code", now, ct);
    }

    public async Task<SignInVerifyResponse> SignInVerifiedAsync(SignInVerifiedRequest request, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var email = SignInPolicy.NormalizeEmail(request.Email);
        var objectId = Guid.TryParse(request.ObjectId, out var oid) ? oid.ToString() : null;

        // Off unless switched on here as well, and only for the one configured tenant: the web app is trusted, but this door
        // must not open just because somebody can call the API.
        if (!_options.MicrosoftEnabled || !Guid.TryParse(_options.MicrosoftTenantId, out var tenant)
            || !Guid.TryParse(request.TenantId, out var requestTenant) || tenant != requestTenant
            || email is null || objectId is null)
            return Failed();

        // Known by the immutable object id: this is the person, whatever the address in the token says today.
        var user = await users.GetByMicrosoftObjectIdAsync(objectId, ct);
        if (user is not null)
        {
            if (!user.IsActive)
            {
                await Audit(user, user.DisplayName, "Sign-in refused", "the account is deactivated (Microsoft)", now, ct);
                return Failed();
            }
            await Audit(user, user.DisplayName, "Signed in", "Microsoft", now, ct);
            return new SignInVerifyResponse { Success = true, UserId = user.Id, DisplayName = user.DisplayName, Email = user.Email };
        }

        // First sign-in with Microsoft: the address only finds the account — it is not proof, so nothing is trusted that the
        // person could not have had before. The account is looked up like for a code (by address, then by user name, which
        // is the address for accounts made at a first sign-in even if an administrator changed the e-mail since).
        var existing = await users.GetByEmailAsync(email, ct) ?? await users.GetByUserNameAsync(email, ct);
        var eligibility = existing is not null
            ? (existing.IsActive ? SignInEligibility.Allowed : SignInEligibility.Deactivated)
            : await policy.GetEligibilityAsync(email, ct);
        // A bootstrap administrator address must first prove the mailbox with a code, so Microsoft never creates it.
        if (eligibility != SignInEligibility.Allowed || (existing is null && policy.IsBootstrapAdmin(email)))
        {
            await Audit(null, email, "Sign-in refused", eligibility == SignInEligibility.Deactivated ? "the account is deactivated (Microsoft)" : "not allowed (Microsoft)", now, ct);
            return Failed();
        }

        // The address belongs to an account that another Microsoft identity already uses: never hand it to a second one.
        if (existing?.MicrosoftObjectId is not null)
        {
            await Audit(existing, existing.DisplayName, "Sign-in refused", "the address belongs to an account bound to another Microsoft identity", now, ct);
            return Failed();
        }

        try
        {
            AppUser person;
            if (existing is not null)
            {
                if (!await users.LinkMicrosoftObjectIdAsync(existing.Id, objectId, ct))
                {
                    // Another sign-in bound the account between the check above and this write. The same identity (the person
                    // finishing two sign-ins at once) is let in; a different one is refused like any account bound to another.
                    var bound = await users.GetByIdAsync(existing.Id, ct);
                    if (bound is { IsActive: true } && string.Equals(bound.MicrosoftObjectId, objectId, StringComparison.OrdinalIgnoreCase))
                    {
                        await Audit(bound, bound.DisplayName, "Signed in", "Microsoft", now, ct);
                        return new SignInVerifyResponse { Success = true, UserId = bound.Id, DisplayName = bound.DisplayName, Email = bound.Email };
                    }
                    await Audit(existing, existing.DisplayName, "Sign-in refused", "the address belongs to an account bound to another Microsoft identity", now, ct);
                    return Failed();
                }
                await Audit(existing, existing.DisplayName, "Microsoft identity linked", "bound at the first sign-in with Microsoft", now, ct);
                person = existing;
            }
            else
            {
                person = new AppUser
                {
                    Id = Guid.NewGuid(), UserName = email, DisplayName = DisplayNameFrom(email), Email = email, Role = UserRole.Requester,
                    IsActive = true, MicrosoftObjectId = objectId
                };
                await users.AddAsync(person, ct);
                await Audit(person, person.DisplayName, "User created",
                    $"{person.UserName} (Requester) — created automatically at the first sign-in (Microsoft)", now, ct);
            }

            await Audit(person, person.DisplayName, "Signed in", "Microsoft", now, ct);
            return new SignInVerifyResponse { Success = true, UserId = person.Id, DisplayName = person.DisplayName, Email = person.Email };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Typically the same person finishing two first sign-ins at once: the other one bound the identity (or made the
            // account) a moment earlier and the database refused the second write. That identity is then known — let it in.
            var winner = await users.GetByMicrosoftObjectIdAsync(objectId, ct);
            if (winner is { IsActive: true })
            {
                await Audit(winner, winner.DisplayName, "Signed in", "Microsoft", now, ct);
                return new SignInVerifyResponse { Success = true, UserId = winner.Id, DisplayName = winner.DisplayName, Email = winner.Email };
            }

            logger.LogError(ex, "A first sign-in with Microsoft could not be completed.");
            return Failed();
        }
    }

    /// <summary>The person is proven to own the address: find the account (created as Requester at the first sign-in) and let them in.</summary>
    private async Task<SignInVerifyResponse> CompleteSignInAsync(string email, string method, DateTime now, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(email, ct) ?? await users.GetByUserNameAsync(email, ct);
        if (user is null)
        {
            if (!await policy.CanSignInAsync(email, ct)) return Failed(); // the domain was withdrawn in the meantime
            var role = policy.IsBootstrapAdmin(email) ? UserRole.Administrator : UserRole.Requester;
            user = new AppUser
            {
                Id = Guid.NewGuid(), UserName = email, DisplayName = DisplayNameFrom(email), Email = email, Role = role, IsActive = true
            };
            await users.AddAsync(user, ct);
            await Audit(user, user.DisplayName, "User created",
                $"{user.UserName} ({RolePermissions.Label(role)}) — created automatically at the first sign-in ({method})", now, ct);
        }

        if (!user.IsActive)
        {
            await Audit(user, user.DisplayName, "Sign-in refused", "the account is deactivated", now, ct);
            return Failed();
        }

        await Audit(user, user.DisplayName, "Signed in", method, now, ct);
        return new SignInVerifyResponse { Success = true, UserId = user.Id, DisplayName = user.DisplayName, Email = user.Email };
    }

    private static SignInVerifyResponse Failed() => new() { Success = false };

    private string Hash(string email, string code)
    {
        if (string.IsNullOrWhiteSpace(_options.CodePepper))
            throw new InvalidOperationException("SignIn:CodePepper is not configured.");
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.CodePepper));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{email}:{code}")));
    }

    /// <summary>"jan.novak@x.example" becomes "Jan Novak".</summary>
    public static string DisplayNameFrom(string email)
    {
        var local = email[..email.IndexOf('@')];
        var words = local.Split(['.', '_', '-', '+'], StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return email;
        return string.Join(' ', words.Select(w => char.ToUpper(w[0], CultureInfo.InvariantCulture) + w[1..]));
    }

    private Task Audit(AppUser? user, string userName, string action, string detail, DateTime now, CancellationToken ct) =>
        audit.AddAsync(new AuditEntry
        {
            Id = Guid.NewGuid(), RequestId = null, At = now, UserId = user?.Id, UserName = userName, Action = action, Detail = detail
        }, ct);
}
