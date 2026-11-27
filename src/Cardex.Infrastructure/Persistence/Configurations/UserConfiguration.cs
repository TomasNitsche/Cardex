using Cardex.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cardex.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> b)
    {
        b.ToTable("Users");
        b.HasKey(u => u.Id);
        b.Property(u => u.Id).ValueGeneratedNever();
        b.Property(u => u.UserName).HasMaxLength(256);
        b.Property(u => u.DisplayName).HasMaxLength(256);
        b.Property(u => u.Email).HasMaxLength(256);
        b.Property(u => u.Role).HasConversion<byte>();
        b.Property(u => u.MicrosoftObjectId).HasMaxLength(36);
        // Not part of the domain entity; the database fills it in.
        b.Property<DateTime>("CreatedAt").HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasIndex(u => u.UserName).IsUnique().HasDatabaseName("UQ_Users_UserName");
        b.HasIndex(u => u.Email).IsUnique().HasDatabaseName("UQ_Users_Email");
        // One Microsoft identity belongs to one account (many accounts have none).
        b.HasIndex(u => u.MicrosoftObjectId).IsUnique().HasFilter("[MicrosoftObjectId] IS NOT NULL").HasDatabaseName("UQ_Users_MicrosoftObjectId");
    }
}
