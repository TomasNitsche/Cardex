using Cardex.Application;
using Cardex.Application.Interfaces.Repositories;
using Cardex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Cardex.Infrastructure.Persistence.Repositories;

public sealed class DocumentRepository(CardexDbContext db) : IDocumentRepository
{
    public async Task<IReadOnlyList<RequestDocument>> ListByRequestAsync(Guid requestId, CancellationToken ct = default) =>
        await db.RequestDocuments.AsNoTracking().Where(d => d.RequestId == requestId).OrderBy(d => d.UploadedAt).ToListAsync(ct);

    public Task<RequestDocument?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.RequestDocuments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task AddAsync(RequestDocument document, CancellationToken ct = default)
    {
        db.RequestDocuments.Add(document);
        try { await db.SaveChangesAsync(ct); }
        finally { db.ChangeTracker.Clear(); }
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var document = await db.RequestDocuments.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (document is null) return;
        db.RequestDocuments.Remove(document);
        try { await db.SaveChangesAsync(ct); }
        finally { db.ChangeTracker.Clear(); }
    }
}

public sealed class AuditRepository(CardexDbContext db) : IAuditRepository
{
    public async Task AddAsync(AuditEntry entry, CancellationToken ct = default)
    {
        db.AuditEntries.Add(entry);
        try { await db.SaveChangesAsync(ct); }
        finally { db.ChangeTracker.Clear(); }
    }

    public async Task<IReadOnlyList<AuditEntry>> ListByRequestAsync(Guid requestId, CancellationToken ct = default) =>
        await db.AuditEntries.AsNoTracking().Where(a => a.RequestId == requestId).OrderBy(a => a.At).ToListAsync(ct);

    public async Task<IReadOnlyList<AuditEntry>> ListDecisionsByUserAsync(Guid userId, CancellationToken ct = default)
    {
        var actions = ApprovalActions.All.ToList();
        return await db.AuditEntries.AsNoTracking()
            .Where(a => a.UserId == userId && a.RequestId != null && actions.Contains(a.Action))
            .OrderByDescending(a => a.At)
            .ToListAsync(ct);
    }
}
