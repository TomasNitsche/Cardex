using System.Collections.Concurrent;
using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Integrations;
using Microsoft.Extensions.Logging;

namespace Cardex.Infrastructure.Integrations;

/// <summary>Fake club registry codebooks for local dev/test. Real rules for which accounts are offered will replace this.</summary>
public sealed class FakeClubRegistryClient : IClubRegistryClient
{
    private static readonly CompanyDto[] Companies =
    [
        new("SPA", "HC Sparta Praha"),
        new("TRI", "HC Oceláři Třinec"),
        new("KOM", "HC Kometa Brno"),
        new("LIB", "Bílí Tygři Liberec")
    ];

    public Task<IReadOnlyList<CompanyDto>> GetCompaniesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<CompanyDto>>(Companies);

    public Task<IReadOnlyList<BankAccountDto>> GetAccountsAsync(string companyCode, bool cardAccountsOnly, CancellationToken ct = default)
    {
        // Stable per company (string.GetHashCode is randomized per process, which would change the numbers between runs).
        var seed = companyCode.ToUpperInvariant() switch { "SPA" => 101, "KOM" => 202, "TRI" => 303, "LIB" => 404, _ => 900 + companyCode.Length };
        var all = new List<BankAccountDto>
        {
            new($"1000{seed}001/9900", "CZK", true),
            new($"1000{seed}002/9900", "EUR", true),
            new($"1000{seed}003/9900", "USD", true),
            new($"1000{seed}004/9900", "CZK", false),
            new($"1000{seed}005/9900", "EUR", false)
        };
        return Task.FromResult<IReadOnlyList<BankAccountDto>>(cardAccountsOnly ? all.Where(a => a.IsCardAccount).ToList() : all);
    }
}

/// <summary>Fake HR directory. The real list is not available yet.</summary>
public sealed class FakeUserDirectoryClient : IUserDirectoryClient
{
    private const string HeadApprover = "head.approver@cardex.test";

    private static readonly Dictionary<string, HolderProfileDto> Profiles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["josef.novak"] = new()
        {
            FirstName = "Josef", LastName = "Novák", Email = "josef.novak@cardex.test", Mobile = "+420 601 000 001",
            JobPosition = "Accountant", CompanyCode = "SPA",
            SupervisorName = "Pavel Miler", SupervisorEmail = "pavel.miler@cardex.test", SupervisorPhone = "+420 601 000 002",
            HeadApproverEmail = HeadApprover
        },
        ["marie.vesela"] = new()
        {
            FirstName = "Marie", LastName = "Veselá", Email = "marie.vesela@cardex.test", Mobile = "+420 601 000 003",
            JobPosition = "Controller", CompanyCode = "KOM",
            SupervisorName = "Pavel Miler", SupervisorEmail = "pavel.miler@cardex.test", SupervisorPhone = "+420 601 000 002",
            // The one company with a different e-commerce approver.
            HeadApproverEmail = "other.head@cardex.test"
        },
        ["jana.cista"] = new()
        {
            FirstName = "Jana", LastName = "Čistá", Email = "jana.cista@cardex.test", Mobile = "+420 601 000 007",
            JobPosition = "Analyst", CompanyCode = "SPA",
            SupervisorName = "Pavel Miler", SupervisorEmail = "pavel.miler@cardex.test", SupervisorPhone = "+420 601 000 002",
            HeadApproverEmail = HeadApprover
        },
        ["pavel.miler"] = new()
        {
            FirstName = "Pavel", LastName = "Miler", Email = "pavel.miler@cardex.test", Mobile = "+420 601 000 002",
            JobPosition = "Head of Accounting", CompanyCode = "SPA",
            SupervisorName = "Head Approver", SupervisorEmail = HeadApprover, SupervisorPhone = "+420 601 000 009",
            HeadApproverEmail = HeadApprover
        }
    };

    public Task<HolderProfileDto?> GetProfileAsync(string userName, CancellationToken ct = default) =>
        Task.FromResult(Profiles.TryGetValue(userName, out var p) ? p : null);
}

/// <summary>Fake mail sender: keeps an outbox in memory and logs the subject. Replace by an SMTP/Graph sender.</summary>
public sealed class InMemoryMailSender(ILogger<InMemoryMailSender> logger, bool logBodies = false) : IMailSender
{
    public ConcurrentQueue<MailMessage> Outbox { get; } = new();

    public Task SendAsync(MailMessage message, CancellationToken ct = default)
    {
        Outbox.Enqueue(message);
        logger.LogInformation("[fake mail] to {To} cc {Cc}: {Subject} ({Count} attachment(s))",
            string.Join(", ", message.To), string.Join(", ", message.Cc), message.Subject, message.Attachments.Count);
        // Local development only (Mail:LogBodies): lets a developer read a sign-in code without a mail server.
        if (logBodies) logger.LogInformation("[fake mail body] {Body}", message.Body);
        return Task.CompletedTask;
    }
}
