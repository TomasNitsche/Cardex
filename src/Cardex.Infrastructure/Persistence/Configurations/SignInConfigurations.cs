using Cardex.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cardex.Infrastructure.Persistence.Configurations;

internal sealed class AllowedDomainConfiguration : IEntityTypeConfiguration<AllowedDomain>
{
    public void Configure(EntityTypeBuilder<AllowedDomain> b)
    {
        b.ToTable("AllowedDomains");
        b.HasKey(d => d.Id);
        b.Property(d => d.Id).ValueGeneratedNever();
        b.Property(d => d.Domain).HasMaxLength(255);
        b.Property(d => d.CompanyName).HasMaxLength(256);
        b.HasIndex(d => d.Domain).IsUnique().HasDatabaseName("UQ_AllowedDomains_Domain");
    }
}

internal sealed class SignInCodeConfiguration : IEntityTypeConfiguration<SignInCode>
{
    public void Configure(EntityTypeBuilder<SignInCode> b)
    {
        b.ToTable("SignInCodes");
        b.HasKey(c => c.Id);
        b.Property(c => c.Id).ValueGeneratedNever();
        b.Property(c => c.Email).HasMaxLength(256);
        b.Property(c => c.CodeHash).HasMaxLength(128);
        b.Property(c => c.RequestIp).HasMaxLength(64);
        b.HasIndex(c => new { c.Email, c.CreatedAt }).HasDatabaseName("IX_SignInCodes_Email");
        b.HasIndex(c => new { c.RequestIp, c.CreatedAt }).HasDatabaseName("IX_SignInCodes_Ip");
    }
}
