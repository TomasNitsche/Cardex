using Cardex.Application;
using Cardex.Application.Services;
using Cardex.Domain.Entities;
using Cardex.Infrastructure.Persistence;
using Cardex.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Cardex.Infrastructure.Tests;

/// <summary>The real EF repositories on a private in-memory store: one fresh "database" per test class instance.</summary>
internal sealed class TestDb
{
    private TestDb(CardexDbContext context, SignInOptions options)
    {
        Context = context;
        Requests = new CardRequestRepository(context);
        Users = new UserRepository(context);
        Documents = new DocumentRepository(context);
        Audit = new AuditRepository(context);
        Domains = new AllowedDomainRepository(context);
        Codes = new SignInCodeRepository(context);
        Options = options;
        Policy = new SignInPolicy(Domains, Users, Microsoft.Extensions.Options.Options.Create(options));
    }

    public CardexDbContext Context { get; }
    public CardRequestRepository Requests { get; }
    public UserRepository Users { get; }
    public DocumentRepository Documents { get; }
    public AuditRepository Audit { get; }
    public AllowedDomainRepository Domains { get; }
    public SignInCodeRepository Codes { get; }
    public SignInOptions Options { get; }
    public SignInPolicy Policy { get; }

    /// <summary>The @cardex.test domain of the dev users is allowed (like the dev seed does), so their requests validate.</summary>
    public static TestDb Create(SignInOptions? options = null)
    {
        var db = new TestDb(new CardexDbContext(new DbContextOptionsBuilder<CardexDbContext>()
            .UseInMemoryDatabase("cardex-test-" + Guid.NewGuid().ToString("N")).Options),
            options ?? new SignInOptions { CodePepper = "test-pepper" });
        db.Domains.AddAsync(new AllowedDomain { Id = Guid.NewGuid(), Domain = DevSeedData.TestDomain, CompanyName = "Test", IsActive = true }).GetAwaiter().GetResult();
        return db;
    }
}

/// <summary>A mail service that is down: every send fails.</summary>
internal sealed class FailingMailSender : Cardex.Application.Interfaces.Integrations.IMailSender
{
    public Task SendAsync(Cardex.Application.Interfaces.Integrations.MailMessage message, CancellationToken ct = default) =>
        throw new HttpRequestException("mail service is down");
}
