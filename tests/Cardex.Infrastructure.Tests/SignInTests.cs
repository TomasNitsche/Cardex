using System.Text.RegularExpressions;
using Cardex.Application;
using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Integrations;
using Cardex.Application.Services;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;
using Cardex.Infrastructure.Integrations;
using Cardex.Infrastructure.Persistence;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Cardex.Infrastructure.Tests;

/// <summary>Sign-in by e-mail code through the real service, repositories and policy (in-memory store, fake mail).</summary>
public sealed partial class SignInTests
{
    private readonly TestDb _db = TestDb.Create();
    private readonly InMemoryMailSender _mail = new(NullLogger<InMemoryMailSender>.Instance);
    private readonly TestClock _clock = new();
    private readonly SignInService _sut;

    public SignInTests()
    {
        _sut = new SignInService(_db.Codes, _db.Policy, _db.Users, _db.Audit, _mail, Options.Create(_db.Options), _clock, NullLogger<SignInService>.Instance);
        _db.Domains.AddAsync(new AllowedDomain { Id = Guid.NewGuid(), Domain = "club.example", CompanyName = "Club", IsActive = true }).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task An_allowed_address_gets_a_code_and_the_first_sign_in_creates_a_requester()
    {
        await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "eva.nova@club.example" });

        var message = Assert.Single(_mail.Outbox);
        Assert.Equal(["eva.nova@club.example"], message.To);
        Assert.DoesNotContain(Code(message), message.Subject); // never in the subject (mail relays log subjects)

        var result = await _sut.VerifyCodeAsync(new SignInVerifyRequest { Email = "eva.nova@club.example", Code = Code(message) });

        Assert.True(result.Success);
        Assert.Equal("Eva Nova", result.DisplayName);
        var user = (await _db.Users.GetByEmailAsync("eva.nova@club.example"))!;
        Assert.Equal(UserRole.Requester, user.Role);
        Assert.True(user.IsActive);
        Assert.Equal(user.Id, result.UserId);
        var actions = (await AuditActions()).ToList();
        Assert.Contains("User created", actions);
        Assert.Contains("Signed in", actions);
    }

    [Fact]
    public async Task Address_and_code_are_matched_without_case_and_surrounding_spaces()
    {
        await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "  Eva.Nova@Club.EXAMPLE " });
        var code = Code(Assert.Single(_mail.Outbox));

        var result = await _sut.VerifyCodeAsync(new SignInVerifyRequest { Email = "EVA.NOVA@club.example", Code = $" {code} " });

        Assert.True(result.Success);
        Assert.Equal("eva.nova@club.example", result.Email);
    }

    [Fact]
    public async Task An_address_of_a_domain_that_is_not_allowed_gets_no_mail_and_cannot_sign_in()
    {
        var response = await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "someone@other.example" });

        Assert.False(response.Throttled); // the answer is the same as for an allowed address
        Assert.Empty(_mail.Outbox);
        Assert.False((await _sut.VerifyCodeAsync(new SignInVerifyRequest { Email = "someone@other.example", Code = "123456" })).Success);
        Assert.Null(await _db.Users.GetByEmailAsync("someone@other.example"));
    }

    [Theory]
    [InlineData("not-an-address")]
    [InlineData("Eva <eva@club.example>")]
    [InlineData("")]
    public async Task Things_that_are_not_plain_addresses_are_refused_quietly(string email)
    {
        var response = await _sut.RequestCodeAsync(new SignInCodeRequest { Email = email });

        Assert.False(response.Throttled);
        Assert.Empty(_mail.Outbox);
    }

    [Fact]
    public async Task A_deactivated_domain_stops_new_sign_ins()
    {
        var domain = (await _db.Domains.GetByDomainAsync("club.example"))!;
        domain.IsActive = false;
        await _db.Domains.UpdateAsync(domain);

        await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "eva.nova@club.example" });

        Assert.Empty(_mail.Outbox);
    }

    [Fact]
    public async Task A_wrong_code_fails_and_after_five_attempts_even_the_right_code_is_refused()
    {
        await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "eva.nova@club.example" });
        var right = Code(Assert.Single(_mail.Outbox));
        var wrong = right == "000000" ? "111111" : "000000";

        for (var i = 0; i < 5; i++)
            Assert.False((await _sut.VerifyCodeAsync(new SignInVerifyRequest { Email = "eva.nova@club.example", Code = wrong })).Success);

        Assert.False((await _sut.VerifyCodeAsync(new SignInVerifyRequest { Email = "eva.nova@club.example", Code = right })).Success);
        Assert.Null(await _db.Users.GetByEmailAsync("eva.nova@club.example"));
    }

    [Fact]
    public async Task A_code_expires_after_ten_minutes()
    {
        await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "eva.nova@club.example" });
        var code = Code(Assert.Single(_mail.Outbox));

        _clock.Advance(TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(1));

        Assert.False((await _sut.VerifyCodeAsync(new SignInVerifyRequest { Email = "eva.nova@club.example", Code = code })).Success);
    }

    [Fact]
    public async Task A_code_can_be_used_only_once()
    {
        await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "eva.nova@club.example" });
        var code = Code(Assert.Single(_mail.Outbox));

        Assert.True((await _sut.VerifyCodeAsync(new SignInVerifyRequest { Email = "eva.nova@club.example", Code = code })).Success);
        Assert.False((await _sut.VerifyCodeAsync(new SignInVerifyRequest { Email = "eva.nova@club.example", Code = code })).Success);
    }

    [Fact]
    public async Task A_new_code_replaces_the_older_one()
    {
        await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "eva.nova@club.example" });
        var first = Code(_mail.Outbox.First());
        await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "eva.nova@club.example" });
        var second = Code(_mail.Outbox.Last());
        if (first == second) return; // 1 in a million: the codes cannot be told apart

        Assert.False((await _sut.VerifyCodeAsync(new SignInVerifyRequest { Email = "eva.nova@club.example", Code = first })).Success);
        Assert.True((await _sut.VerifyCodeAsync(new SignInVerifyRequest { Email = "eva.nova@club.example", Code = second })).Success);
    }

    [Fact]
    public async Task Requests_are_throttled_per_address_and_the_limit_is_the_same_for_every_address()
    {
        for (var i = 0; i < 5; i++)
        {
            Assert.False((await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "eva.nova@club.example" })).Throttled);
            Assert.False((await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "nobody@other.example" })).Throttled);
        }

        Assert.True((await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "eva.nova@club.example" })).Throttled);
        Assert.True((await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "nobody@other.example" })).Throttled);

        _clock.Advance(TimeSpan.FromMinutes(16)); // the window has passed
        Assert.False((await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "eva.nova@club.example" })).Throttled);
    }

    [Fact]
    public async Task Requests_are_throttled_per_client_address()
    {
        for (var i = 0; i < 20; i++)
            Assert.False((await _sut.RequestCodeAsync(new SignInCodeRequest { Email = $"person{i}@club.example", ClientIp = "10.0.0.7" })).Throttled);

        Assert.True((await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "one.more@club.example", ClientIp = "10.0.0.7" })).Throttled);
        Assert.False((await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "one.more@club.example", ClientIp = "10.0.0.8" })).Throttled);
    }

    [Fact]
    public async Task A_deactivated_user_cannot_sign_in_even_from_an_allowed_domain()
    {
        await _db.Users.AddAsync(new AppUser { Id = Guid.NewGuid(), UserName = "old.user", DisplayName = "Old User", Email = "old.user@club.example", Role = UserRole.Requester, IsActive = false });

        await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "old.user@club.example" });

        Assert.Empty(_mail.Outbox);
    }

    [Fact]
    public async Task A_user_an_administrator_added_may_sign_in_even_when_the_domain_is_not_on_the_list()
    {
        var existing = new AppUser { Id = Guid.NewGuid(), UserName = "kamil.kolar", DisplayName = "Kamil Kolář", Email = "kamil@small-club.example", Role = UserRole.Processor, IsActive = true };
        await _db.Users.AddAsync(existing);

        await _sut.RequestCodeAsync(new SignInCodeRequest { Email = "kamil@small-club.example" });
        var result = await _sut.VerifyCodeAsync(new SignInVerifyRequest { Email = "kamil@small-club.example", Code = Code(Assert.Single(_mail.Outbox)) });

        Assert.True(result.Success);
        Assert.Equal(existing.Id, result.UserId); // the same account, not a new one
        Assert.Equal(UserRole.Processor, (await _db.Users.GetByIdAsync(existing.Id))!.Role);
    }

    [Fact]
    public async Task A_bootstrap_address_may_always_sign_in_and_is_created_as_administrator()
    {
        var db = TestDb.Create(new SignInOptions { CodePepper = "test-pepper", BootstrapAdminEmails = "first.admin@cardex.test" });
        var sut = new SignInService(db.Codes, db.Policy, db.Users, db.Audit, _mail, Options.Create(db.Options), _clock, NullLogger<SignInService>.Instance);

        await sut.RequestCodeAsync(new SignInCodeRequest { Email = "First.Admin@cardex.test" });
        var result = await sut.VerifyCodeAsync(new SignInVerifyRequest { Email = "first.admin@cardex.test", Code = Code(Assert.Single(_mail.Outbox)) });

        Assert.True(result.Success);
        Assert.Equal(UserRole.Administrator, (await db.Users.GetByEmailAsync("first.admin@cardex.test"))!.Role);
    }

    [Fact]
    public async Task A_failed_mail_does_not_change_the_answer()
    {
        var sut = new SignInService(_db.Codes, _db.Policy, _db.Users, _db.Audit, new FailingMailSender(), Options.Create(_db.Options), _clock, NullLogger<SignInService>.Instance);

        var response = await sut.RequestCodeAsync(new SignInCodeRequest { Email = "eva.nova@club.example" });

        Assert.False(response.Throttled);
    }

    [Theory]
    [InlineData("jan.novak@x.example", "Jan Novak")]
    [InlineData("eva_nova-kralova@x.example", "Eva Nova Kralova")]
    [InlineData("a@x.example", "A")]
    public void The_name_is_made_from_the_address(string email, string expected) =>
        Assert.Equal(expected, SignInService.DisplayNameFrom(email));

    private static string Code(MailMessage message) => CodePattern().Match(message.Body) is { Success: true } m ? m.Groups[1].Value : throw new InvalidOperationException("No code in the mail.");

    private Task<List<string>> AuditActions() =>
        Task.FromResult(_db.Context.AuditEntries.Where(a => a.RequestId == null).Select(a => a.Action).ToList());

    [GeneratedRegex(@"<strong>(\d{6})</strong>")]
    private static partial Regex CodePattern();


    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }
}
