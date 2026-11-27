using Cardex.Domain.Entities;
using Cardex.Domain.Enums;

namespace Cardex.Infrastructure.Persistence;

/// <summary>Dev users (match the fake user directory) and demo requests.</summary>
public static class DevSeedData
{
    /// <summary>The e-mail domain of all dev users; seeded as an allowed domain.</summary>
    public const string TestDomain = "cardex.test";
    public static readonly Guid JosefId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");
    public static readonly Guid PavelId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    public static readonly Guid MarieId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000003");
    public static readonly Guid HeadId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000004");
    public static readonly Guid ProcessorId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000005");
    public static readonly Guid AdminId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000006");
    /// <summary>A requester with no card, no request and no approver function: the "first visit" experience.</summary>
    public static readonly Guid FreshId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000007");
    /// <summary>An assistant: requests cards for other people.</summary>
    public static readonly Guid AssistantId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000008");

    public static IReadOnlyList<AppUser> Users() =>
    [
        new() { Id = JosefId, UserName = "josef.novak", DisplayName = "Josef Novák", Email = "josef.novak@cardex.test", Role = UserRole.Requester },
        new() { Id = PavelId, UserName = "pavel.miler", DisplayName = "Pavel Miler", Email = "pavel.miler@cardex.test", Role = UserRole.Requester },
        new() { Id = MarieId, UserName = "marie.vesela", DisplayName = "Marie Veselá", Email = "marie.vesela@cardex.test", Role = UserRole.Requester },
        new() { Id = HeadId, UserName = "head.approver", DisplayName = "Head Approver", Email = "head.approver@cardex.test", Role = UserRole.Requester },
        new() { Id = ProcessorId, UserName = "marta.processor", DisplayName = "Marta Procházková (Card Office)", Email = "marta.prochazkova@cardex.test", Role = UserRole.Processor },
        new() { Id = AdminId, UserName = "cardex.admin", DisplayName = "Cardex Admin", Email = "cardex.admin@cardex.test", Role = UserRole.Administrator },
        new() { Id = FreshId, UserName = "jana.cista", DisplayName = "Jana Čistá", Email = "jana.cista@cardex.test", Role = UserRole.Requester },
        new() { Id = AssistantId, UserName = "alena.asistentova", DisplayName = "Alena Asistentová", Email = "alena.asistentova@cardex.test", Role = UserRole.Requester, IsAssistant = true }
    ];

    public static IReadOnlyList<CardRequest> Requests()
    {
        var now = DateTime.UtcNow;
        return
        [
            new()
            {
                Type = RequestType.New, Status = RequestStatus.Completed, CreatedAt = now.AddDays(-40), UpdatedAt = now.AddDays(-30),
                RequesterUserId = PavelId, CompanyCode = "SPA", CompanyName = "HC Sparta Praha",
                MainAccount = new() { AccountNumber = "1000101001/9900", Currency = "CZK" },
                FirstName = "Pavel", LastName = "Miler", Email = "pavel.miler@cardex.test", Mobile = "+420 601 000 002",
                JobPosition = "Head of Accounting", SupervisorName = "Head Approver", SupervisorEmail = "head.approver@cardex.test", SupervisorPhone = "+420 601 000 009",
                CardTypeCode = "MC_GOLD", WeeklyLimitCash = 50_000, WeeklyLimitNonCash = 450_000, WeeklyLimitTotal = 500_000,
                CardLast4 = "4821", CardValidTo = DateOnly.FromDateTime(now.AddYears(3)), HandoverDate = DateOnly.FromDateTime(now.AddDays(-28)),
                SalaryDeductionAgreementSigned = true, SignedByHolder = true
            },
            new()
            {
                Type = RequestType.New, Status = RequestStatus.PendingSupervisor, CreatedAt = now.AddDays(-2), UpdatedAt = now.AddDays(-2),
                RequesterUserId = JosefId, CompanyCode = "SPA", CompanyName = "HC Sparta Praha",
                MainAccount = new() { AccountNumber = "1000101001/9900", Currency = "CZK" },
                FirstName = "Josef", LastName = "Novák", Email = "josef.novak@cardex.test", Mobile = "+420 601 000 001",
                JobPosition = "Accountant", SupervisorName = "Pavel Miler", SupervisorEmail = "pavel.miler@cardex.test", SupervisorPhone = "+420 601 000 002",
                CardTypeCode = "MC_EMBOSSED", WeeklyLimitCash = 20_000, WeeklyLimitNonCash = 180_000, WeeklyLimitTotal = 200_000
            },
            new()
            {
                Type = RequestType.New, Status = RequestStatus.PendingHeadApproval, CreatedAt = now.AddDays(-5), UpdatedAt = now.AddDays(-1),
                RequesterUserId = MarieId, CompanyCode = "KOM", CompanyName = "HC Kometa Brno",
                MainAccount = new() { AccountNumber = "1000202001/9900", Currency = "CZK" },
                FirstName = "Marie", LastName = "Veselá", Email = "marie.vesela@cardex.test", Mobile = "+420 601 000 003",
                JobPosition = "Controller", SupervisorName = "Pavel Miler", SupervisorEmail = "pavel.miler@cardex.test", SupervisorPhone = "+420 601 000 002",
                CardTypeCode = "MC_EMBOSSED", WeeklyLimitCash = 20_000, WeeklyLimitNonCash = 180_000, WeeklyLimitTotal = 200_000,
                ECommerce = true, HeadApproverEmail = "head.approver@cardex.test"
            }
        ];
    }
}
