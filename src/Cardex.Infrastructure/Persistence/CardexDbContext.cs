using Cardex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Cardex.Infrastructure.Persistence;

/// <summary>EF Core model of the register. Entities stay free of EF attributes; the mapping lives in <c>Configurations/</c>.</summary>
public sealed class CardexDbContext(DbContextOptions<CardexDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<CardRequest> CardRequests => Set<CardRequest>();
    public DbSet<RequestDocument> RequestDocuments => Set<RequestDocument>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<AllowedDomain> AllowedDomains => Set<AllowedDomain>();
    public DbSet<SignInCode> SignInCodes => Set<SignInCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CardexDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // All timestamps are UTC; DATETIME2 comes back as Kind=Unspecified, so mark it (ToLocalTime() in the UI relies on it).
        configurationBuilder.Properties<DateTime>()
            .HaveConversion<UtcDateTimeConverter>()
            .HaveColumnType("datetime2(3)");
    }
}
