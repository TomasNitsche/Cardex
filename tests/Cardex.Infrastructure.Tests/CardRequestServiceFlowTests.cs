using Cardex.Application;
using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Security;
using Cardex.Application.Services;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;
using Cardex.Infrastructure.Integrations;
using Cardex.Infrastructure.Persistence;
using Cardex.Infrastructure.Persistence.Repositories;
using Cardex.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Cardex.Infrastructure.Tests;

/// <summary>Workflow through the real service with in-memory repositories and fake integrations.</summary>
public sealed class CardRequestServiceFlowTests
{
    private readonly TestDb _db = TestDb.Create();
    private readonly TestUser _user = new();
    private readonly InMemoryMailSender _mail = new(NullLogger<InMemoryMailSender>.Instance);
    private readonly CardRequestService _sut;

    public CardRequestServiceFlowTests()
    {
        var db = _db;
        var storage = new FileStorageRepository(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Storage:RootPath"] = Path.Combine(Path.GetTempPath(), "cardex-tests-" + Guid.NewGuid().ToString("N")) }).Build());
        _sut = new CardRequestService(db.Requests, db.Documents, db.Audit,
            storage, new FakeClubRegistryClient(), _mail, _user, new RequestAccessService(), Microsoft.Extensions.Options.Options.Create(new MailRoutingOptions()), db.Policy, db.Users);
    }

    [Fact]
    public async Task Create_with_submit_goes_to_supervisor_and_notifies_him()
    {
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var result = await _sut.CreateAsync(Input(submit: true));

        Assert.True(result.Success);
        var detail = await _sut.GetAsync(result.Id!.Value);
        Assert.Equal(RequestStatus.PendingSupervisor, detail!.Status);
        Assert.Contains(_mail.Outbox, m => m.To.Contains("pavel.miler@cardex.test"));
    }

    [Fact]
    public async Task Approval_does_not_mail_the_bank_the_processor_sends_it_with_processor_in_copy()
    {
        var id = await CreateSubmitted(ecommerce: false);

        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        Assert.True((await _sut.ApproveAsync(id, new DecisionInput())).Success);
        Assert.Equal(RequestStatus.Approved, (await _sut.GetAsync(id))!.Status);
        Assert.DoesNotContain(_mail.Outbox, m => m.To.Contains("bank@example.test"));

        _user.Set(DevSeedData.ProcessorId, "marta.prochazkova@cardex.test", UserRole.Processor);
        Assert.True((await _sut.ProcessAsync(id, new ProcessingInput { SendToBank = true })).Success);

        Assert.Equal(RequestStatus.SentToBank, (await _sut.GetAsync(id))!.Status);
        Assert.Contains(_mail.Outbox, m => m.To.Contains("bank@example.test") && m.Cc.Contains("card-office@example.test"));
        Assert.False((await _sut.ProcessAsync(id, new ProcessingInput { SendToBank = true })).Success);   // only once
    }

    [Fact]
    public async Task An_approved_request_can_be_recorded_as_sent_by_hand_without_mailing_the_bank()
    {
        var id = await CreateSubmitted(ecommerce: false);
        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        await _sut.ApproveAsync(id, new DecisionInput());

        _user.Set(DevSeedData.ProcessorId, "marta.prochazkova@cardex.test", UserRole.Processor);
        Assert.True((await _sut.ProcessAsync(id, new ProcessingInput { MarkSentByHand = true })).Success);

        Assert.Equal(RequestStatus.SentToBank, (await _sut.GetAsync(id))!.Status);
        Assert.DoesNotContain(_mail.Outbox, m => m.To.Contains("bank@example.test"));
        Assert.False((await _sut.ProcessAsync(id, new ProcessingInput { SendToBank = true })).Success);
    }

    [Fact]
    public async Task An_approved_request_cannot_be_completed_before_it_was_sent_to_the_bank()
    {
        var id = await CreateSubmitted(ecommerce: false);
        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        await _sut.ApproveAsync(id, new DecisionInput());

        _user.Set(DevSeedData.ProcessorId, "marta.prochazkova@cardex.test", UserRole.Processor);
        var result = await _sut.ProcessAsync(id, new ProcessingInput { CardLast4 = "1234", HandoverDate = new DateOnly(2026, 10, 1), Complete = true });

        Assert.False(result.Success);
        Assert.False((await _sut.ProcessAsync(id, new ProcessingInput { MarkAwaitingSignature = true })).Success);
    }

    [Fact]
    public async Task Once_sent_to_the_bank_the_requester_can_no_longer_edit()
    {
        var id = await CreateSubmitted(ecommerce: false);
        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        await _sut.ApproveAsync(id, new DecisionInput());
        _user.Set(DevSeedData.ProcessorId, "marta.prochazkova@cardex.test", UserRole.Processor);
        await _sut.ProcessAsync(id, new ProcessingInput { SendToBank = true });

        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        Assert.False((await _sut.GetAsync(id))!.CanEdit);
        Assert.False((await _sut.UpdateAsync(id, Input(false))).Success);
    }

    [Fact]
    public async Task Approve_with_ecommerce_needs_head_approval_before_bank()
    {
        var id = await CreateSubmitted(ecommerce: true);

        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        await _sut.ApproveAsync(id, new DecisionInput());
        Assert.Equal(RequestStatus.PendingHeadApproval, (await _sut.GetAsync(id))!.Status);
        Assert.DoesNotContain(_mail.Outbox, m => m.To.Contains("bank@example.test"));

        _user.Set(DevSeedData.HeadId, "head.approver@cardex.test");
        await _sut.ApproveAsync(id, new DecisionInput());
        Assert.Equal(RequestStatus.Approved, (await _sut.GetAsync(id))!.Status);
        Assert.DoesNotContain(_mail.Outbox, m => m.To.Contains("bank@example.test"));   // Card Office sends it
    }

    [Fact]
    public async Task Edit_after_approval_restarts_the_approval()
    {
        var id = await CreateSubmitted(ecommerce: false);
        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        await _sut.ApproveAsync(id, new DecisionInput());

        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var edit = Input(false);
        edit.JobPosition = "Senior accountant";
        Assert.True((await _sut.UpdateAsync(id, edit)).Success);

        Assert.Equal(RequestStatus.PendingSupervisor, (await _sut.GetAsync(id))!.Status);
    }

    [Fact]
    public async Task Stranger_cannot_read_or_edit_a_foreign_request()
    {
        var id = await CreateSubmitted(ecommerce: false);

        _user.Set(DevSeedData.MarieId, "marie.vesela@cardex.test");
        Assert.Null(await _sut.GetAsync(id));
        Assert.False((await _sut.UpdateAsync(id, Input(false))).Success);
    }

    [Fact]
    public async Task Reject_requires_a_note()
    {
        var id = await CreateSubmitted(ecommerce: false);
        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");

        Assert.False((await _sut.RejectAsync(id, new DecisionInput { Note = " " })).Success);
        Assert.True((await _sut.RejectAsync(id, new DecisionInput { Note = "Not needed" })).Success);
        Assert.Equal(RequestStatus.Rejected, (await _sut.GetAsync(id))!.Status);
    }

    [Fact]
    public async Task Approval_history_keeps_the_decisions_of_the_approver_after_the_request_leaves_his_queue()
    {
        var approved = await CreateSubmitted(ecommerce: false);
        var rejected = await CreateSubmitted(ecommerce: false);

        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        Assert.Empty(await _sut.ListApprovalHistoryAsync());
        await _sut.ApproveAsync(approved, new DecisionInput { Note = "OK" });
        await _sut.RejectAsync(rejected, new DecisionInput { Note = "Not needed" });

        Assert.Empty(await _sut.ListPendingApprovalsAsync());
        var history = await _sut.ListApprovalHistoryAsync();
        Assert.Equal(2, history.Count);
        Assert.Equal("Rejected", history[0].Decision);
        Assert.Equal("Not needed", history[0].Note);
        var approvedRow = Assert.Single(history, h => h.RequestId == approved);
        Assert.Equal("Approved", approvedRow.Decision);
        Assert.Equal(RequestStatus.Approved, approvedRow.CurrentStatus);
        Assert.True(approvedRow.CanOpen);
    }

    [Fact]
    public async Task Approval_history_contains_only_own_decisions()
    {
        var id = await CreateSubmitted(ecommerce: false);
        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        await _sut.ApproveAsync(id, new DecisionInput());

        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        Assert.Empty(await _sut.ListApprovalHistoryAsync());
    }

    [Fact]
    public async Task Processor_completes_approved_request_and_requester_can_no_longer_edit()
    {
        var id = await CreateSubmitted(ecommerce: false);
        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        await _sut.ApproveAsync(id, new DecisionInput());

        _user.Set(DevSeedData.ProcessorId, "marta.prochazkova@cardex.test", UserRole.Processor);
        Assert.True((await _sut.ProcessAsync(id, new ProcessingInput { SendToBank = true })).Success);
        var done = await _sut.ProcessAsync(id, new ProcessingInput { CardLast4 = "1234", HandoverDate = new DateOnly(2026, 10, 1), Complete = true });
        Assert.True(done.Success);

        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var detail = await _sut.GetAsync(id);
        Assert.Equal(RequestStatus.Completed, detail!.Status);
        Assert.False(detail.CanEdit);
    }

    [Fact]
    public async Task Complete_requires_card_number_and_handover_date()
    {
        var id = await CreateSubmitted(ecommerce: false);
        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        await _sut.ApproveAsync(id, new DecisionInput());

        _user.Set(DevSeedData.ProcessorId, "marta.prochazkova@cardex.test", UserRole.Processor);
        Assert.False((await _sut.ProcessAsync(id, new ProcessingInput { Complete = true })).Success);
        Assert.False((await _sut.ProcessAsync(id, new ProcessingInput { CardLast4 = "12345" })).Success);
    }

    private async Task<Guid> CreateSubmitted(bool ecommerce)
    {
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var input = Input(submit: true);
        input.ECommerce = ecommerce;
        input.HeadApproverEmail = ecommerce ? "head.approver@cardex.test" : "";
        var result = await _sut.CreateAsync(input);
        Assert.True(result.Success, string.Join("; ", result.Errors));
        return result.Id!.Value;
    }

    [Fact]
    public async Task The_approval_mail_links_to_the_request_and_encodes_what_the_requester_typed()
    {
        var db = TestDb.Create();
        var storage = new FileStorageRepository(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Storage:RootPath"] = Path.Combine(Path.GetTempPath(), "cardex-tests-" + Guid.NewGuid().ToString("N")) }).Build());
        var sut = new CardRequestService(db.Requests, db.Documents, db.Audit, storage, new FakeClubRegistryClient(), _mail, _user,
            new RequestAccessService(), Microsoft.Extensions.Options.Options.Create(new MailRoutingOptions { AppBaseUrl = "https://cardex.example.test/" }), db.Policy, db.Users);
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var input = Input(submit: true);
        input.LastName = "<b>Novák</b>";

        var result = await sut.CreateAsync(input);

        Assert.True(result.Success, string.Join("; ", result.Errors));
        var message = Assert.Single(_mail.Outbox, m => m.To.Contains("pavel.miler@cardex.test"));
        Assert.Contains($"href=\"https://cardex.example.test/requests/{result.Id}\"", message.Body);
        Assert.DoesNotContain("<b>", message.Body);
        Assert.Contains("&lt;b&gt;", message.Body);
    }

    [Fact]
    public async Task A_failing_bank_mail_keeps_the_request_approved_and_the_processor_records_sending_by_hand()
    {
        var db = TestDb.Create();
        var storage = new FileStorageRepository(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Storage:RootPath"] = Path.Combine(Path.GetTempPath(), "cardex-tests-" + Guid.NewGuid().ToString("N")) }).Build());
        var sut = new CardRequestService(db.Requests, db.Documents, db.Audit, storage, new FakeClubRegistryClient(), new FailingMailSender(), _user,
            new RequestAccessService(), Microsoft.Extensions.Options.Options.Create(new MailRoutingOptions()), db.Policy, db.Users);
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var created = await sut.CreateAsync(Input(submit: true));
        Assert.True(created.Success, string.Join("; ", created.Errors));

        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        Assert.True((await sut.ApproveAsync(created.Id!.Value, new DecisionInput())).Success);

        _user.Set(DevSeedData.ProcessorId, "marta.prochazkova@cardex.test", UserRole.Processor);
        var sent = await sut.ProcessAsync(created.Id.Value, new ProcessingInput { SendToBank = true });

        Assert.False(sent.Success);
        var detail = (await sut.GetAsync(created.Id.Value))!;
        Assert.Equal(RequestStatus.Approved, detail.Status);
        Assert.Contains(detail.History, h => h.Action == "Sending to bank failed");
        Assert.DoesNotContain(detail.History, h => h.Action == "Sent to bank");

        Assert.True((await sut.ProcessAsync(created.Id.Value, new ProcessingInput { MarkSentByHand = true })).Success);
        detail = (await sut.GetAsync(created.Id.Value))!;
        Assert.Equal(RequestStatus.SentToBank, detail.Status);
        Assert.Contains(detail.History, h => h.Action == "Sent to bank" && h.Detail!.Contains("outside the application"));
    }

    [Fact]
    public async Task What_an_approver_writes_in_a_note_is_encoded_in_the_mail_to_the_requester()
    {
        var id = await CreateSubmitted(ecommerce: false);

        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        Assert.True((await _sut.RejectAsync(id, new DecisionInput { Note = "see <a href=\"http://evil.example\">here</a>" })).Success);

        var message = Assert.Single(_mail.Outbox, m => m.To.Contains("josef.novak@cardex.test") && m.Subject.Contains("rejected", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("<a ", message.Body);
        Assert.Contains("&lt;a href=", message.Body);
    }

    [Fact]
    public async Task A_deactivated_supervisor_is_reported_as_deactivated_not_as_a_foreign_domain()
    {
        var db = TestDb.Create();
        await db.Users.AddAsync(new AppUser { Id = Guid.NewGuid(), UserName = "gone.boss", DisplayName = "Gone Boss", Email = "gone.boss@cardex.test", Role = UserRole.Requester, IsActive = false });
        var storage = new FileStorageRepository(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Storage:RootPath"] = Path.Combine(Path.GetTempPath(), "cardex-tests-" + Guid.NewGuid().ToString("N")) }).Build());
        var sut = new CardRequestService(db.Requests, db.Documents, db.Audit, storage, new FakeClubRegistryClient(), _mail, _user,
            new RequestAccessService(), Microsoft.Extensions.Options.Options.Create(new MailRoutingOptions()), db.Policy, db.Users);
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var input = Input(submit: true);
        input.SupervisorEmail = "gone.boss@cardex.test";

        var result = await sut.CreateAsync(input);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("deactivated"));
        Assert.DoesNotContain(result.Errors, e => e.Contains("may use the application"));
    }

    [Fact]
    public async Task An_approver_whose_domain_may_not_sign_in_is_refused_so_the_request_cannot_get_stuck()
    {
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var input = Input(submit: true);
        input.SupervisorEmail = "boss@unknown-company.example";

        var result = await _sut.CreateAsync(input);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("approver", StringComparison.OrdinalIgnoreCase));
    }

    // ── assistant, holder, no approver, waiting for signature ──

    [Fact]
    public async Task A_requester_without_the_assistant_function_cannot_request_a_card_for_somebody_else()
    {
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var input = Input(submit: true);
        input.Email = "marie.vesela@cardex.test";

        var result = await _sut.CreateAsync(input);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("assistant function"));
    }

    [Fact]
    public async Task An_assistant_requests_a_card_for_somebody_else_and_both_see_it_but_nobody_else()
    {
        _user.Set(DevSeedData.AssistantId, "alena.asistentova@cardex.test", assistant: true);
        var result = await _sut.CreateAsync(Input(submit: true));   // holder Josef Novák
        Assert.True(result.Success, string.Join("; ", result.Errors));
        var id = result.Id!.Value;
        Assert.Contains(await _sut.ListMineAsync(), r => r.Id == id);

        _user.Set(DevSeedData.JosefId, "JOSEF.NOVAK@cardex.test");      // the holder signs in himself
        Assert.Contains(await _sut.ListMineAsync(), r => r.Id == id);
        Assert.NotNull(await _sut.GetAsync(id));

        _user.Set(DevSeedData.MarieId, "marie.vesela@cardex.test");
        Assert.DoesNotContain(await _sut.ListMineAsync(), r => r.Id == id);
        Assert.Null(await _sut.GetAsync(id));
    }

    [Fact]
    public async Task Without_the_assistant_function_a_former_assistant_no_longer_sees_requests_filed_for_others()
    {
        _user.Set(DevSeedData.AssistantId, "alena.asistentova@cardex.test", assistant: true);
        var forJosef = (await _sut.CreateAsync(Input(submit: true))).Id!.Value;
        var own = Input(submit: true);
        own.FirstName = "Alena"; own.LastName = "Asistentová"; own.Email = "alena.asistentova@cardex.test";
        var forHerself = (await _sut.CreateAsync(own)).Id!.Value;

        _user.Set(DevSeedData.AssistantId, "alena.asistentova@cardex.test", assistant: false);   // an administrator removed the function

        var mine = await _sut.ListMineAsync();
        Assert.DoesNotContain(mine, r => r.Id == forJosef);
        Assert.Contains(mine, r => r.Id == forHerself);
        Assert.Null(await _sut.GetAsync(forJosef));
    }

    [Fact]
    public async Task An_assistant_cannot_request_a_card_for_a_holder_outside_the_allowed_companies()
    {
        _user.Set(DevSeedData.AssistantId, "alena.asistentova@cardex.test", assistant: true);
        var input = Input(submit: true);
        input.Email = "someone@unknown-company.example";

        var result = await _sut.CreateAsync(input);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("card holder's e-mail address is not from a company"));
    }

    [Fact]
    public async Task An_assistant_cannot_be_the_ecommerce_approver_of_a_request_they_file()
    {
        _user.Set(DevSeedData.AssistantId, "alena.asistentova@cardex.test", assistant: true);
        var input = Input(submit: true);
        input.ECommerce = true;
        input.HeadApproverEmail = "alena.asistentova@cardex.test";

        var result = await _sut.CreateAsync(input);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("e-commerce approver of a request you file"));
    }

    [Fact]
    public async Task A_return_reaches_the_holder_and_the_assistant_who_filed_the_request()
    {
        await _db.Users.AddAsync(new AppUser { Id = DevSeedData.AssistantId, UserName = "alena.asistentova", DisplayName = "Alena Asistentová", Email = "alena.asistentova@cardex.test", IsAssistant = true });
        _user.Set(DevSeedData.AssistantId, "alena.asistentova@cardex.test", assistant: true);
        var id = (await _sut.CreateAsync(Input(submit: true))).Id!.Value;
        Assert.Equal("Alena Asistentová", (await _sut.GetAsync(id))!.FiledByName);

        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        Assert.True((await _sut.ReturnForCompletionAsync(id, new DecisionInput { Note = "Limits too high" })).Success);

        var mail = Assert.Single(_mail.Outbox, m => m.Subject.Contains("returned for completion"));
        Assert.Contains("josef.novak@cardex.test", mail.To);
        Assert.Contains("alena.asistentova@cardex.test", mail.To);
    }

    [Fact]
    public async Task Without_an_approver_the_request_waits_for_the_processor_and_nothing_goes_to_the_bank()
    {
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var input = Input(submit: true);
        input.NoApproverNeeded = true;
        input.SupervisorName = input.SupervisorEmail = input.SupervisorPhone = "";

        var result = await _sut.CreateAsync(input);

        Assert.True(result.Success, string.Join("; ", result.Errors));
        var detail = (await _sut.GetAsync(result.Id!.Value))!;
        Assert.Equal(RequestStatus.Approved, detail.Status);
        Assert.DoesNotContain(detail.Progress, s => s.Label == "Approver");
        Assert.DoesNotContain(_mail.Outbox, m => m.To.Contains("bank@example.test"));
        Assert.Contains("Card Office checks", detail.NextText);
        Assert.Contains(detail.History, h => h.Action == "Submitted for approval" && h.Detail!.Contains("Without an approver"));
    }

    [Fact]
    public async Task Without_an_approver_but_with_ecommerce_the_ecommerce_approver_decides()
    {
        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var input = Input(submit: true);
        input.NoApproverNeeded = true;
        input.ECommerce = true;
        input.HeadApproverEmail = "head.approver@cardex.test";

        var id = (await _sut.CreateAsync(input)).Id!.Value;

        var detail = (await _sut.GetAsync(id))!;
        Assert.Equal(RequestStatus.PendingHeadApproval, detail.Status);
        Assert.Equal("", detail.SupervisorEmail);    // the named approver is dropped: nobody gets a right from it
        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        Assert.Null(await _sut.GetAsync(id));
    }

    [Fact]
    public async Task The_processor_marks_waiting_for_signature_and_can_complete_from_there()
    {
        var id = await CreateSubmitted(ecommerce: false);
        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        await _sut.ApproveAsync(id, new DecisionInput());

        _user.Set(DevSeedData.ProcessorId, "marta.prochazkova@cardex.test", UserRole.Processor);
        Assert.True((await _sut.ProcessAsync(id, new ProcessingInput { SendToBank = true })).Success);
        Assert.True((await _sut.ProcessAsync(id, new ProcessingInput { MarkAwaitingSignature = true })).Success);
        var detail = (await _sut.GetAsync(id))!;
        Assert.Equal(RequestStatus.AwaitingSignature, detail.Status);
        Assert.Contains(detail.History, h => h.Action == "Waiting for signature");
        Assert.False((await _sut.ProcessAsync(id, new ProcessingInput { MarkAwaitingSignature = true })).Success);

        Assert.True((await _sut.ProcessAsync(id, new ProcessingInput { CardLast4 = "4821", HandoverDate = new DateOnly(2026, 11, 26), Complete = true })).Success);
        Assert.Equal(RequestStatus.Completed, (await _sut.GetAsync(id))!.Status);
    }

    private static CardRequestInput Input(bool submit) => new()
    {
        CompanyCode = "SPA",
        MainAccount = new() { AccountNumber = "1000101001/9900", Currency = "CZK" },
        FirstName = "Josef", LastName = "Novák", Email = "josef.novak@cardex.test", Mobile = "+420 601 000 001", JobPosition = "Accountant",
        SupervisorName = "Pavel Miler", SupervisorEmail = "pavel.miler@cardex.test", SupervisorPhone = "+420 601 000 002",
        CardTypeCode = "MC_EMBOSSED", WeeklyLimitCash = 20_000, WeeklyLimitNonCash = 180_000, WeeklyLimitTotal = 200_000,
        Submit = submit
    };

    private sealed class TestUser : ICurrentUserAccessor
    {
        public CurrentUserContext? Current { get; private set; }
        public CurrentUserContext GetRequired() => Current ?? throw new UnauthorizedAccessException();
        public void Set(Guid id, string email, UserRole role = UserRole.Requester, bool assistant = false) => Current = new(id, email, email, email, role, assistant);
    }
}
