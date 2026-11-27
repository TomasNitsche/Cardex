using Cardex.Application;
using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Security;
using Cardex.Application.Services;
using Cardex.Domain.Enums;
using Cardex.Infrastructure.Integrations;
using Cardex.Infrastructure.Persistence;
using Cardex.Infrastructure.Persistence.Repositories;
using Cardex.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Cardex.Infrastructure.Tests;

/// <summary>Change requests and new-card-after-block through the real service with in-memory repositories.</summary>
public sealed class ChangeRequestFlowTests
{
    private readonly TestUser _user = new();
    private readonly InMemoryMailSender _mail = new(NullLogger<InMemoryMailSender>.Instance);
    private readonly CardRequestService _sut;

    public ChangeRequestFlowTests()
    {
        var db = TestDb.Create();
        var storage = new FileStorageRepository(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Storage:RootPath"] = Path.Combine(Path.GetTempPath(), "cardex-tests-" + Guid.NewGuid().ToString("N")) }).Build());
        _sut = new CardRequestService(db.Requests, db.Documents, db.Audit,
            storage, new FakeClubRegistryClient(), _mail, _user, new RequestAccessService(), Microsoft.Extensions.Options.Options.Create(new MailRoutingOptions()), db.Policy, db.Users);
    }

    [Fact]
    public async Task Block_with_new_card_prepares_a_reissue_request_for_the_holder()
    {
        var card = await IssueCard();

        var change = ChangeOf(card);
        change.BlockCard = true;
        change.IssueNewAfterBlock = true;
        var changeId = await CreateAndComplete(card, change);

        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var blocked = (await _sut.GetAsync(card))!;
        Assert.True(blocked.IsBlocked);
        Assert.NotNull(blocked.BlockedAt);
        Assert.Equal(RequestStatus.Completed, (await _sut.GetAsync(changeId))!.Status);

        var mine = await _sut.ListMineAsync();
        var reissue = Assert.Single(mine, r => r.Type == RequestType.NewAfterBlock);
        Assert.Equal(RequestStatus.New, reissue.Status);
        Assert.Equal(card, reissue.TargetRequestId);
        Assert.False(mine.Single(r => r.Id == card).CanReissue);   // already prepared
        Assert.False(mine.Single(r => r.Id == card).CanChange);    // blocked
    }

    [Fact]
    public async Task Permanent_limit_change_updates_the_card_but_a_temporary_one_does_not()
    {
        var card = await IssueCard();

        var permanent = ChangeOf(card);
        permanent.WeeklyLimitCash = 10_000;
        permanent.WeeklyLimitNonCash = 90_000;
        permanent.WeeklyLimitTotal = 100_000;
        permanent.LimitChange = LimitChangeKind.Permanent;
        await CreateAndComplete(card, permanent);
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        Assert.Equal(100_000m, (await _sut.GetAsync(card))!.WeeklyLimitTotal);

        var temporary = ChangeOf(card);
        temporary.WeeklyLimitCash = 10_000;
        temporary.WeeklyLimitNonCash = 190_000;
        temporary.WeeklyLimitTotal = 200_000;
        temporary.LimitChange = LimitChangeKind.Temporary;
        temporary.TemporaryFrom = DateOnly.FromDateTime(DateTime.UtcNow);
        temporary.TemporaryTo = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7));
        await CreateAndComplete(card, temporary);
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        Assert.Equal(100_000m, (await _sut.GetAsync(card))!.WeeklyLimitTotal);
    }

    [Fact]
    public async Task Change_detail_lists_original_versus_requested()
    {
        var card = await IssueCard();
        var change = ChangeOf(card);
        change.Mobile = "+420 777 000 000";
        var id = (await _sut.CreateAsync(change)).Id!.Value;

        var detail = (await _sut.GetAsync(id))!;
        var line = Assert.Single(detail.ChangeLines);
        Assert.Equal(("Mobile", "+420 601 000 001", "+420 777 000 000"), (line.Field, line.Original, line.Requested));
        Assert.NotNull(detail.TargetNumber);
    }

    [Fact]
    public async Task A_stranger_cannot_change_a_foreign_card()
    {
        var card = await IssueCard();

        _user.Set(DevSeedData.MarieId, "marie.vesela@cardex.test");
        var change = ChangeOf(card);
        change.BlockCard = true;
        Assert.False((await _sut.CreateAsync(change)).Success);
    }

    [Fact]
    public async Task Only_one_open_change_per_card_and_none_on_a_blocked_card()
    {
        var card = await IssueCard();
        var first = ChangeOf(card);
        first.ResetBankingPassword = true;
        Assert.True((await _sut.CreateAsync(first)).Success);
        Assert.False((await _sut.CreateAsync(first)).Success);

        var blockCard = await IssueCard();
        var block = ChangeOf(blockCard);
        block.BlockCard = true;
        await CreateAndComplete(blockCard, block);

        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var again = ChangeOf(blockCard);
        again.ResetBankingPassword = true;
        Assert.Contains("blocked", (await _sut.CreateAsync(again)).Errors.Single());
    }

    [Fact]
    public async Task Reissue_needs_a_blocked_card_and_only_once()
    {
        var card = await IssueCard();
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var early = ReissueOf(card);
        Assert.False((await _sut.CreateAsync(early)).Success);   // not blocked yet

        var block = ChangeOf(card);
        block.BlockCard = true;
        await CreateAndComplete(card, block);

        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        Assert.True((await _sut.CreateAsync(ReissueOf(card))).Success);
        Assert.False((await _sut.CreateAsync(ReissueOf(card))).Success);   // already requested
    }

    [Fact]
    public async Task Requester_cannot_name_himself_as_approver()
    {
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var input = NewCard();
        input.SupervisorEmail = "josef.novak@cardex.test";
        Assert.Contains((await _sut.CreateAsync(input)).Errors, e => e.Contains("approver cannot be the card holder"));
    }

    [Fact]
    public async Task Change_cannot_move_the_card_to_another_company_or_type()
    {
        var card = await IssueCard();
        var change = ChangeOf(card);
        change.ResetBankingPassword = true;
        var id = (await _sut.CreateAsync(change)).Id!.Value;

        var edit = ChangeOf(card);
        edit.ResetBankingPassword = true;
        edit.CompanyCode = "KOM";
        edit.CardTypeCode = "MC_GOLD";
        Assert.True((await _sut.UpdateAsync(id, edit)).Success);

        var detail = (await _sut.GetAsync(id))!;
        Assert.Equal("SPA", detail.CompanyCode);
        Assert.Equal("MC_EMBOSSED", detail.CardTypeCode);
    }

    // ── helpers ─────────────────────────────────────────────

    /// <summary>A completed card of Josef (created, approved by Pavel, handed over by the processor). Leaves Josef as the current user.</summary>
    private async Task<Guid> IssueCard()
    {
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var id = (await _sut.CreateAsync(NewCard())).Id!.Value;
        await ApproveAndComplete(id, new ProcessingInput { CardLast4 = "4821", HandoverDate = new DateOnly(2026, 10, 1), Complete = true });
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        return id;
    }

    private async Task<Guid> CreateAndComplete(Guid card, CardRequestInput change)
    {
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var result = await _sut.CreateAsync(change);
        Assert.True(result.Success, string.Join("; ", result.Errors));
        await ApproveAndComplete(result.Id!.Value, new ProcessingInput { Complete = true });
        return result.Id!.Value;
    }

    private async Task ApproveAndComplete(Guid id, ProcessingInput processing)
    {
        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        Assert.True((await _sut.ApproveAsync(id, new DecisionInput())).Success);
        _user.Set(DevSeedData.ProcessorId, "marta.prochazkova@cardex.test", UserRole.Processor);
        Assert.True((await _sut.ProcessAsync(id, new ProcessingInput { SendToBank = true })).Success);
        var done = await _sut.ProcessAsync(id, processing);
        Assert.True(done.Success, string.Join("; ", done.Errors));
    }

    private CardRequestInput ChangeOf(Guid card)
    {
        var input = NewCard();
        input.Type = RequestType.Change;
        input.TargetRequestId = card;
        input.Submit = true;
        return input;
    }

    private static CardRequestInput ReissueOf(Guid card)
    {
        var input = NewCard();
        input.Type = RequestType.NewAfterBlock;
        input.TargetRequestId = card;
        input.Submit = true;
        return input;
    }

    private static CardRequestInput NewCard() => new()
    {
        Type = RequestType.New,
        CompanyCode = "SPA",
        MainAccount = new() { AccountNumber = "1000101001/9900", Currency = "CZK" },
        FirstName = "Josef", LastName = "Novák", Email = "josef.novak@cardex.test", Mobile = "+420 601 000 001", JobPosition = "Accountant",
        SupervisorName = "Pavel Miler", SupervisorEmail = "pavel.miler@cardex.test", SupervisorPhone = "+420 601 000 002",
        CardTypeCode = "MC_EMBOSSED", WeeklyLimitCash = 20_000, WeeklyLimitNonCash = 180_000, WeeklyLimitTotal = 200_000,
        Submit = true
    };

    private sealed class TestUser : ICurrentUserAccessor
    {
        public CurrentUserContext? Current { get; private set; }
        public CurrentUserContext GetRequired() => Current ?? throw new UnauthorizedAccessException();
        public void Set(Guid id, string email, UserRole role = UserRole.Requester) => Current = new(id, email, email, email, role);
    }
}
