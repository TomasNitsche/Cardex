using Cardex.Application.Interfaces.Repositories;
using Cardex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Cardex.Infrastructure.Persistence.Repositories;

public sealed class AllowedDomainRepository(CardexDbContext db) : IAllowedDomainRepository
{
    public async Task<IReadOnlyList<AllowedDomain>> ListAsync(CancellationToken ct = default) =>
        await db.AllowedDomains.AsNoTracking().OrderBy(d => d.Domain).ToListAsync(ct);

    public Task<AllowedDomain?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.AllowedDomains.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct);

    // Domains are stored in lower case, so an exact comparison is case-insensitive on every provider.
    public Task<AllowedDomain?> GetByDomainAsync(string domain, CancellationToken ct = default)
    {
        var d = domain.Trim().ToLowerInvariant();
        return db.AllowedDomains.AsNoTracking().FirstOrDefaultAsync(x => x.Domain == d, ct);
    }

    public async Task AddAsync(AllowedDomain domain, CancellationToken ct = default)
    {
        db.AllowedDomains.Add(domain);
        try { await db.SaveChangesAsync(ct); }
        finally { db.ChangeTracker.Clear(); }
    }

    public async Task UpdateAsync(AllowedDomain domain, CancellationToken ct = default)
    {
        var existing = await db.AllowedDomains.FirstOrDefaultAsync(d => d.Id == domain.Id, ct)
            ?? throw new InvalidOperationException("Domain not found.");
        // The domain itself never changes.
        existing.CompanyName = domain.CompanyName;
        existing.IsActive = domain.IsActive;
        try { await db.SaveChangesAsync(ct); }
        finally { db.ChangeTracker.Clear(); }
    }
}

public sealed class SignInCodeRepository(CardexDbContext db) : ISignInCodeRepository
{
    private static readonly SemaphoreSlim InMemoryLock = new(1, 1);

    public async Task AddAsync(SignInCode code, CancellationToken ct = default)
    {
        db.SignInCodes.Add(code);
        await SaveAsync(ct);
    }

    // On SQL Server one conditional UPDATE decides, so parallel requests cannot overwrite each other's counts or both
    // consume a code. The in-memory store (development, tests) has no such statement; it serialises the same steps instead.
    public async Task<bool> TryRegisterAttemptAsync(Guid id, int maxAttempts, CancellationToken ct = default)
    {
        if (db.Database.IsRelational())
            return await db.SignInCodes.Where(c => c.Id == id && c.Attempts < maxAttempts)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Attempts, c => c.Attempts + 1), ct) == 1;

        await InMemoryLock.WaitAsync(ct);
        try
        {
            var code = await db.SignInCodes.FirstOrDefaultAsync(c => c.Id == id && c.Attempts < maxAttempts, ct);
            if (code is null) return false;
            code.Attempts++;
            await SaveAsync(ct);
            return true;
        }
        finally { InMemoryLock.Release(); }
    }

    public async Task<bool> TryConsumeAsync(Guid id, DateTime now, CancellationToken ct = default)
    {
        if (db.Database.IsRelational())
            return await db.SignInCodes.Where(c => c.Id == id && c.ConsumedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.ConsumedAt, now), ct) == 1;

        await InMemoryLock.WaitAsync(ct);
        try
        {
            var code = await db.SignInCodes.FirstOrDefaultAsync(c => c.Id == id && c.ConsumedAt == null, ct);
            if (code is null) return false;
            code.ConsumedAt = now;
            await SaveAsync(ct);
            return true;
        }
        finally { InMemoryLock.Release(); }
    }

    public Task<SignInCode?> GetLatestUsableAsync(string email, DateTime now, CancellationToken ct = default) =>
        db.SignInCodes.AsNoTracking()
            .Where(c => c.Email == email && c.CodeHash != null && c.ConsumedAt == null && c.ExpiresAt > now)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(ct);

    public async Task InvalidateUsableAsync(string email, DateTime now, CancellationToken ct = default)
    {
        var open = await db.SignInCodes.Where(c => c.Email == email && c.CodeHash != null && c.ConsumedAt == null && c.ExpiresAt > now).ToListAsync(ct);
        if (open.Count == 0) return;
        foreach (var c in open) c.ConsumedAt = now;
        await SaveAsync(ct);
    }

    public Task<int> CountByEmailSinceAsync(string email, DateTime since, CancellationToken ct = default) =>
        db.SignInCodes.CountAsync(c => c.Email == email && c.CreatedAt >= since, ct);

    public Task<int> CountByIpSinceAsync(string ip, DateTime since, CancellationToken ct = default) =>
        db.SignInCodes.CountAsync(c => c.RequestIp == ip && c.CreatedAt >= since, ct);

    public async Task DeleteCreatedBeforeAsync(DateTime cutoff, CancellationToken ct = default)
    {
        var old = await db.SignInCodes.Where(c => c.CreatedAt < cutoff).ToListAsync(ct);
        if (old.Count == 0) return;
        db.SignInCodes.RemoveRange(old);
        await SaveAsync(ct);
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        finally { db.ChangeTracker.Clear(); }
    }
}
