using Cardex.Domain.Entities;

namespace Cardex.Application.Interfaces.Repositories;

public interface ICardRequestRepository
{
    Task<CardRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<CardRequest>> ListAllAsync(CancellationToken ct = default);
    /// <summary>Requests the user filed and, with <paramref name="holderEmail"/>, also those naming that e-mail as the card holder (filed for them by an assistant).</summary>
    Task<IReadOnlyList<CardRequest>> ListByRequesterAsync(Guid requesterUserId, string? holderEmail = null, CancellationToken ct = default);
    /// <summary>Requests waiting for a decision of the person with this e-mail (either approval step).</summary>
    Task<IReadOnlyList<CardRequest>> ListPendingForApproverAsync(string email, CancellationToken ct = default);
    /// <summary>Requests (any status) that name this e-mail as supervisor or e-commerce approver — tells whether the person acts as an approver at all.</summary>
    Task<IReadOnlyList<CardRequest>> ListNamedAsApproverAsync(string email, CancellationToken ct = default);
    /// <summary>Inserts (assigning Id/Number) or updates.</summary>
    Task SaveAsync(CardRequest request, CancellationToken ct = default);
    /// <summary>
    /// Moves the request from <paramref name="from"/> to <paramref name="to"/> only if it is still in <paramref name="from"/>,
    /// as one atomic step. False when somebody else changed it first (e.g. two processors clicking "Send to bank" at once).
    /// </summary>
    Task<bool> TryChangeStatusAsync(Guid id, Domain.Enums.RequestStatus from, Domain.Enums.RequestStatus to, DateTime updatedAt, CancellationToken ct = default);
}

public interface IUserRepository
{
    Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<AppUser?> GetByUserNameAsync(string userName, CancellationToken ct = default);
    /// <summary>Case-insensitive; the e-mail address identifies a person across both ways of signing in.</summary>
    Task<AppUser?> GetByEmailAsync(string email, CancellationToken ct = default);
    /// <summary>The account bound to this Microsoft object id (GUID text, any case), or null.</summary>
    Task<AppUser?> GetByMicrosoftObjectIdAsync(string objectId, CancellationToken ct = default);
    /// <summary>
    /// Binds a Microsoft object id to the account (done once, at the first sign-in with Microsoft) — only while the account has
    /// none, checked and written at once. False when the account does not exist or is already bound (to any identity).
    /// </summary>
    Task<bool> LinkMicrosoftObjectIdAsync(Guid userId, string objectId, CancellationToken ct = default);
    /// <summary>Removes the binding (an administrator's repair: a re-created Entra account has a new object id); the next sign-in with Microsoft binds again.</summary>
    Task UnlinkMicrosoftObjectIdAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<AppUser>> ListAsync(CancellationToken ct = default);
    /// <summary>Idempotent insert (used by the dev seeder).</summary>
    Task AddIfNotExistsAsync(AppUser user, CancellationToken ct = default);
    /// <summary>Creates a user; the caller has already checked that the user name and e-mail are free.</summary>
    Task AddAsync(AppUser user, CancellationToken ct = default);
    /// <summary>Updates display name, e-mail, role and active flag (the user name never changes).</summary>
    Task UpdateAsync(AppUser user, CancellationToken ct = default);
}

public interface IDocumentRepository
{
    Task<IReadOnlyList<RequestDocument>> ListByRequestAsync(Guid requestId, CancellationToken ct = default);
    Task<RequestDocument?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(RequestDocument document, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface IAuditRepository
{
    Task AddAsync(AuditEntry entry, CancellationToken ct = default);
    Task<IReadOnlyList<AuditEntry>> ListByRequestAsync(Guid requestId, CancellationToken ct = default);
    /// <summary>The approver decisions (<see cref="ApprovalActions.All"/>) made by this user, newest first.</summary>
    Task<IReadOnlyList<AuditEntry>> ListDecisionsByUserAsync(Guid userId, CancellationToken ct = default);
}

public interface IAllowedDomainRepository
{
    Task<IReadOnlyList<AllowedDomain>> ListAsync(CancellationToken ct = default);
    Task<AllowedDomain?> GetByIdAsync(Guid id, CancellationToken ct = default);
    /// <summary>The domain as stored (lower case, no "@"), whether it is active or not.</summary>
    Task<AllowedDomain?> GetByDomainAsync(string domain, CancellationToken ct = default);
    Task AddAsync(AllowedDomain domain, CancellationToken ct = default);
    Task UpdateAsync(AllowedDomain domain, CancellationToken ct = default);
}

public interface ISignInCodeRepository
{
    Task AddAsync(SignInCode code, CancellationToken ct = default);
    /// <summary>Counts one attempt unless the code already used up its attempts; true when the attempt was counted. Atomic: parallel attempts cannot overwrite each other's count.</summary>
    Task<bool> TryRegisterAttemptAsync(Guid id, int maxAttempts, CancellationToken ct = default);
    /// <summary>Marks the code as used; true only for the one caller that got there first (a code works once).</summary>
    Task<bool> TryConsumeAsync(Guid id, DateTime now, CancellationToken ct = default);
    /// <summary>The newest code of the address that can still be used (has a hash, not consumed, not expired).</summary>
    Task<SignInCode?> GetLatestUsableAsync(string email, DateTime now, CancellationToken ct = default);
    /// <summary>Marks the unused codes of the address as consumed (a new code replaces the older ones).</summary>
    Task InvalidateUsableAsync(string email, DateTime now, CancellationToken ct = default);
    Task<int> CountByEmailSinceAsync(string email, DateTime since, CancellationToken ct = default);
    Task<int> CountByIpSinceAsync(string ip, DateTime since, CancellationToken ct = default);
    Task DeleteCreatedBeforeAsync(DateTime cutoff, CancellationToken ct = default);
}
