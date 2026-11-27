using Cardex.Application;
using Cardex.Application.Interfaces.Integrations;
using Cardex.Application.Interfaces.Repositories;
using Cardex.Application.Interfaces.Services;
using Cardex.Infrastructure.Integrations;
using Cardex.Infrastructure.Persistence;
using Cardex.Infrastructure.Persistence.Repositories;
using Cardex.Infrastructure.Storage;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Cardex.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// <c>Persistence:Provider</c> = <c>Sql</c> (SQL Server via EF Core, connection string "Cardex") or
    /// <c>InMemory</c> (default; EF Core in-memory store for local development and tests). The repositories are the same for both.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MailRoutingOptions>(configuration.GetSection(MailRoutingOptions.SectionName));
        services.AddSingleton<IFileStorage, FileStorageRepository>();
        services.AddScoped<IDevSeedService, DevSeedService>();

        var provider = configuration["Persistence:Provider"] ?? "InMemory";
        // One private in-memory store per registration, so two hosts in one process (tests) never share data.
        var inMemoryStoreName = "Cardex-" + Guid.NewGuid().ToString("N");
        services.AddDbContext<CardexDbContext>(options =>
        {
            if (string.Equals(provider, "Sql", StringComparison.OrdinalIgnoreCase))
            {
                var connectionString = configuration.GetConnectionString("Cardex")
                    ?? throw new InvalidOperationException("ConnectionStrings:Cardex is required when Persistence:Provider=Sql.");
                options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
            }
            else if (string.Equals(provider, "InMemory", StringComparison.OrdinalIgnoreCase))
            {
                options.UseInMemoryDatabase(inMemoryStoreName);
            }
            else
            {
                throw new InvalidOperationException($"Unknown Persistence:Provider '{provider}'. Use 'Sql' or 'InMemory'.");
            }
        });

        services.AddScoped<ICardRequestRepository, CardRequestRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IAuditRepository, AuditRepository>();
        services.AddScoped<IAllowedDomainRepository, AllowedDomainRepository>();
        services.AddScoped<ISignInCodeRepository, SignInCodeRepository>();
        services.Configure<SignInOptions>(configuration.GetSection(SignInOptions.SectionName));

        // Integrations: real implementations (ClubRegistry / HR directory) will be selected by "<Name>:Provider".
        services.AddSingleton<IClubRegistryClient, FakeClubRegistryClient>();
        services.AddSingleton<IUserDirectoryClient, FakeUserDirectoryClient>();
        AddMail(services, configuration);

        return services;
    }

    /// <summary><c>Mail:Provider</c> = <c>InMemory</c> (default; nothing leaves the process — mails are kept in an outbox and logged).</summary>
    private static void AddMail(IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Mail:Provider"] ?? "InMemory";
        if (string.Equals(provider, "InMemory", StringComparison.OrdinalIgnoreCase))
        {
            var logBodies = configuration.GetValue("Mail:LogBodies", false);
            services.AddSingleton<IMailSender>(sp => new InMemoryMailSender(
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<InMemoryMailSender>>(), logBodies));
        }
        else
        {
            throw new InvalidOperationException($"Unknown Mail:Provider '{provider}'. Use 'InMemory' (nothing is ever sent).");
        }
    }

    /// <summary>
    /// Prepares the database on startup. Sql: applies the pending EF migrations when <c>Database:AutoMigrate</c> is true
    /// (otherwise the schema is managed by <c>dotnet ef database update</c> or the deployment). InMemory: creates the store.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, IConfiguration configuration, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CardexDbContext>();

        if (db.Database.IsRelational())
        {
            if (!configuration.GetValue("Database:AutoMigrate", false)) return;
            try
            {
                await db.Database.MigrateAsync(ct);
            }
            catch (SqlException ex) when (ex.Number == 2714) // "There is already an object named ..."
            {
                throw new InvalidOperationException(
                    "The database already has the Cardex tables but no migration history: it was probably created by the former SQL scripts. " +
                    "Drop the development database once and start again (see database/README.md, section 'Old databases').", ex);
            }
        }
        else
        {
            await db.Database.EnsureCreatedAsync(ct);
        }
    }
}
