using Cardex.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cardex.Infrastructure.Persistence.Configurations;

internal sealed class RequestDocumentConfiguration : IEntityTypeConfiguration<RequestDocument>
{
    public void Configure(EntityTypeBuilder<RequestDocument> b)
    {
        b.ToTable("RequestDocuments");
        b.HasKey(d => d.Id);
        b.Property(d => d.Id).ValueGeneratedNever();
        b.Property(d => d.FileName).HasMaxLength(260);
        b.Property(d => d.ContentType).HasMaxLength(200);
        b.Property(d => d.StorageKey).HasMaxLength(500);
        b.Property(d => d.UploadedByName).HasMaxLength(256);
        b.HasOne<CardRequest>().WithMany().HasForeignKey(d => d.RequestId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_RequestDocuments_Request");
        b.HasIndex(d => d.RequestId).HasDatabaseName("IX_RequestDocuments_Request");
    }
}

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> b)
    {
        b.ToTable("AuditEntries");
        b.HasKey(a => a.Id);
        b.Property(a => a.Id).ValueGeneratedNever();
        b.Property(a => a.UserName).HasMaxLength(256);
        b.Property(a => a.Action).HasMaxLength(200);
        b.Property(a => a.Detail).HasMaxLength(2000);
        b.HasIndex(a => new { a.RequestId, a.At }).HasDatabaseName("IX_AuditEntries_Request");
        b.HasIndex(a => new { a.UserId, a.At }).HasDatabaseName("IX_AuditEntries_User");
    }
}
