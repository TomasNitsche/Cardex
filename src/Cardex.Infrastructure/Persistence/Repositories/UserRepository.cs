using Cardex.Application.Interfaces.Repositories;
using Cardex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Cardex.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(CardexDbContext db) : IUserRepository
{
    public Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);

    // SQL Server compares case-insensitively by collation (and can use the unique index); the in-memory store does not.
    public Task<AppUser?> GetByUserNameAsync(string userName, CancellationToken ct = default) =>
        db.Database.IsRelational()
            ? db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserName == userName, ct)
            : db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserName.ToLower() == userName.ToLower(), ct);

    public Task<AppUser?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        var e = email.Trim();
        return db.Database.IsRelational()
            ? db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == e, ct)
            : db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email.ToLower() == e.ToLower(), ct);
    }

    // Object ids are stored as lower-case GUID text, so an exact comparison is case-insensitive on every provider.
    public Task<AppUser?> GetByMicrosoftObjectIdAsync(string objectId, CancellationToken ct = default)
    {
        var id = objectId.Trim().ToLowerInvariant();
        return db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.MicrosoftObjectId == id, ct);
    }

    public async Task<bool> LinkMicrosoftObjectIdAsync(Guid userId, string objectId, CancellationToken ct = default)
    {
        var id = objectId.Trim().ToLowerInvariant();

        // SQL Server: one conditional UPDATE, so of two sign-ins binding the same account at once only the first one wins.
        if (db.Database.IsRelational())
            return await db.Users.Where(u => u.Id == userId && u.MicrosoftObjectId == null)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.MicrosoftObjectId, id), ct) == 1;

        // The in-memory store has no ExecuteUpdate: the same check on the tracked row (one process, good enough for development and tests).
        var existing = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (existing is null || existing.MicrosoftObjectId is not null)
        {
            db.ChangeTracker.Clear();
            return false;
        }
        existing.MicrosoftObjectId = id;
        await SaveAndDetachAsync(ct);
        return true;
    }

    public async Task UnlinkMicrosoftObjectIdAsync(Guid userId, CancellationToken ct = default)
    {
        var existing = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct) ?? throw new InvalidOperationException("User not found.");
        existing.MicrosoftObjectId = null;
        await SaveAndDetachAsync(ct);
    }

    public async Task<IReadOnlyList<AppUser>> ListAsync(CancellationToken ct = default) =>
        await db.Users.AsNoTracking().OrderByDescending(u => u.IsActive).ThenBy(u => u.DisplayName).ToListAsync(ct);

    public async Task AddIfNotExistsAsync(AppUser user, CancellationToken ct = default)
    {
        if (await GetByIdAsync(user.Id, ct) is not null || await GetByUserNameAsync(user.UserName, ct) is not null) return;
        try
        {
            await AddAsync(user, ct);
        }
        catch (DbUpdateException)
        {
            // Another instance may have inserted the same user between the check and the insert: then it exists, which is all that was asked.
            if (await GetByUserNameAsync(user.UserName, ct) is null && await GetByIdAsync(user.Id, ct) is null) throw;
        }
    }

    public async Task AddAsync(AppUser user, CancellationToken ct = default)
    {
        db.Users.Add(user);
        await SaveAndDetachAsync(ct);
    }

    public async Task UpdateAsync(AppUser user, CancellationToken ct = default)
    {
        var existing = await db.Users.FirstOrDefaultAsync(u => u.Id == user.Id, ct)
            ?? throw new InvalidOperationException("User not found.");
        // The user name is the login key and never changes.
        existing.DisplayName = user.DisplayName;
        existing.Email = user.Email;
        existing.Role = user.Role;
        existing.IsActive = user.IsActive;
        existing.IsECommerceApprover = user.IsECommerceApprover;
        existing.IsAssistant = user.IsAssistant;
        await SaveAndDetachAsync(ct);
    }

    private async Task SaveAndDetachAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        finally { db.ChangeTracker.Clear(); }
    }
}
