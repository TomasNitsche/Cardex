using System.Security.Claims;
using Cardex.Application;
using Cardex.Application.DTOs;
using Cardex.Application.Services;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;
using Cardex.Infrastructure.Integrations;
using Cardex.Infrastructure.Persistence;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Cardex.Infrastructure.Tests;

/// <summary>
/// Sign-in with a Microsoft identity: the person is recognised by the immutable object id of the one company tenant; the
/// e-mail address of the token only finds the account the first time. The permission rules are those of the code sign-in.
/// </summary>
public sealed class MicrosoftSignInTests
{
    private const string Tenant = "11111111-2222-3333-4444-555555555555";
    private const string Eva = "aaaaaaaa-0000-0000-0000-000000000001";
    private const string Other = "aaaaaaaa-0000-0000-0000-000000000002";

    private readonly TestDb _db;
    private readonly SignInService _sut;

    public MicrosoftSignInTests() : this(new SignInOptions { CodePepper = "test-pepper", MicrosoftEnabled = true, MicrosoftTenantId = Tenant }) { }

    private MicrosoftSignInTests(SignInOptions options)
    {
        _db = TestDb.Create(options);
        _sut = Create(_db);
        _db.Domains.AddAsync(new AllowedDomain { Id = Guid.NewGuid(), Domain = "cardex.test", CompanyName = "SPA", IsActive = true }).GetAwaiter().GetResult();
    }

    private static SignInService Create(TestDb db) =>
        new(db.Codes, db.Policy, db.Users, db.Audit, new InMemoryMailSender(NullLogger<InMemoryMailSender>.Instance),
            Options.Create(db.Options), TimeProvider.System, NullLogger<SignInService>.Instance);

    private static SignInVerifiedRequest Token(string email, string oid = Eva, string tenant = Tenant) =>
        new() { Email = email, ObjectId = oid, TenantId = tenant };

    [Fact]
    public async Task A_member_of_an_allowed_domain_gets_an_account_bound_to_the_object_id()
    {
        var result = await _sut.SignInVerifiedAsync(Token("Eva.Nova@cardex.test"));

        Assert.True(result.Success);
        Assert.Equal("Eva Nova", result.DisplayName);
        var user = (await _db.Users.GetByEmailAsync("eva.nova@cardex.test"))!;
        Assert.Equal(UserRole.Requester, user.Role);
        Assert.Equal(Eva, user.MicrosoftObjectId);
        Assert.Contains(_db.Context.AuditEntries.Where(a => a.RequestId == null).ToList(), a => a.Action == "Signed in" && a.Detail == "Microsoft");
    }

    [Fact]
    public async Task The_person_is_known_by_the_object_id_even_when_the_address_in_the_token_changes()
    {
        var first = await _sut.SignInVerifiedAsync(Token("eva.nova@cardex.test"));

        var second = await _sut.SignInVerifiedAsync(Token("eva.kralova@cardex.test")); // renamed in the tenant

        Assert.True(second.Success);
        Assert.Equal(first.UserId, second.UserId);
        Assert.Single(await _db.Users.ListAsync());
    }

    [Fact]
    public async Task Somebody_else_cannot_take_over_an_account_by_presenting_its_address()
    {
        await _sut.SignInVerifiedAsync(Token("eva.nova@cardex.test", Eva));

        var attacker = await _sut.SignInVerifiedAsync(Token("eva.nova@cardex.test", Other));

        Assert.False(attacker.Success);
        Assert.Equal(Eva, (await _db.Users.GetByEmailAsync("eva.nova@cardex.test"))!.MicrosoftObjectId);
    }

    [Fact]
    public async Task An_account_made_by_code_is_bound_at_the_first_sign_in_with_Microsoft_and_keeps_its_role()
    {
        var admin = new AppUser { Id = Guid.NewGuid(), UserName = "cardex.admin", DisplayName = "Admin", Email = "cardex.admin@cardex.test", Role = UserRole.Administrator, IsActive = true };
        await _db.Users.AddAsync(admin);

        var result = await _sut.SignInVerifiedAsync(Token("cardex.admin@cardex.test", Eva));

        Assert.True(result.Success);
        Assert.Equal(admin.Id, result.UserId);
        var stored = (await _db.Users.GetByIdAsync(admin.Id))!;
        Assert.Equal(UserRole.Administrator, stored.Role);
        Assert.Equal(Eva, stored.MicrosoftObjectId);
        Assert.False((await _sut.SignInVerifiedAsync(Token("cardex.admin@cardex.test", Other))).Success); // a second identity is refused
    }

    [Fact]
    public async Task A_bootstrap_address_without_an_account_is_never_created_by_Microsoft()
    {
        var db = TestDb.Create(new SignInOptions { CodePepper = "test-pepper", MicrosoftEnabled = true, MicrosoftTenantId = Tenant, BootstrapAdminEmails = "first.admin@cardex.test" });
        var sut = Create(db);

        var result = await sut.SignInVerifiedAsync(Token("first.admin@cardex.test"));

        Assert.False(result.Success); // the first administrator proves the mailbox with a code first
        Assert.Null(await db.Users.GetByEmailAsync("first.admin@cardex.test"));
    }

    [Fact]
    public async Task It_is_off_unless_the_API_switched_it_on()
    {
        var db = TestDb.Create(new SignInOptions { CodePepper = "test-pepper" }); // MicrosoftEnabled defaults to false
        var sut = Create(db);
        await db.Domains.AddAsync(new AllowedDomain { Id = Guid.NewGuid(), Domain = "cardex.test", CompanyName = "SPA", IsActive = true });

        Assert.False((await sut.SignInVerifiedAsync(Token("eva.nova@cardex.test"))).Success);
        Assert.Null(await db.Users.GetByEmailAsync("eva.nova@cardex.test"));
    }

    [Fact]
    public async Task A_token_from_another_tenant_is_refused()
    {
        var result = await _sut.SignInVerifiedAsync(Token("eva.nova@cardex.test", Eva, "99999999-9999-9999-9999-999999999999"));

        Assert.False(result.Success);
    }

    [Fact]
    public async Task A_domain_that_is_not_allowed_and_a_deactivated_user_are_refused()
    {
        Assert.False((await _sut.SignInVerifiedAsync(Token("someone@other.example"))).Success);
        Assert.Null(await _db.Users.GetByEmailAsync("someone@other.example"));

        await _db.Users.AddAsync(new AppUser { Id = Guid.NewGuid(), UserName = "old", DisplayName = "Old", Email = "old@cardex.test", Role = UserRole.Requester, IsActive = false });
        Assert.False((await _sut.SignInVerifiedAsync(Token("old@cardex.test", Other))).Success);
    }

    [Fact]
    public async Task An_account_whose_user_name_is_the_old_address_is_found_even_after_an_administrator_changed_the_e_mail()
    {
        // Made at a first sign-in (user name = address), then the administrator changed the e-mail.
        var existing = new AppUser { Id = Guid.NewGuid(), UserName = "eva.nova@cardex.test", DisplayName = "Eva Nova", Email = "eva.kralova@cardex.test", Role = UserRole.Requester, IsActive = true };
        await _db.Users.AddAsync(existing);

        var result = await _sut.SignInVerifiedAsync(Token("eva.nova@cardex.test"));

        Assert.True(result.Success);
        Assert.Equal(existing.Id, result.UserId); // not a second account, not an error on the unique user name
        Assert.Equal(Eva, (await _db.Users.GetByIdAsync(existing.Id))!.MicrosoftObjectId);
        Assert.Single(await _db.Users.ListAsync());
    }

    [Fact]
    public async Task A_deactivated_account_found_by_its_user_name_is_refused()
    {
        await _db.Users.AddAsync(new AppUser { Id = Guid.NewGuid(), UserName = "eva.nova@cardex.test", DisplayName = "Eva", Email = "eva.kralova@cardex.test", Role = UserRole.Requester, IsActive = false });

        Assert.False((await _sut.SignInVerifiedAsync(Token("eva.nova@cardex.test"))).Success);
    }

    [Fact]
    public async Task Two_first_sign_ins_of_the_same_person_at_once_end_with_one_account_and_a_sign_in()
    {
        // The other request wins the race: it makes the account (with this identity) just before this one writes.
        var racing = new RacingUsers(_db.Users, Eva);
        var sut = new SignInService(_db.Codes, _db.Policy, racing, _db.Audit, new InMemoryMailSender(NullLogger<InMemoryMailSender>.Instance),
            Options.Create(_db.Options), TimeProvider.System, NullLogger<SignInService>.Instance);

        var result = await sut.SignInVerifiedAsync(Token("eva.nova@cardex.test", Eva));

        Assert.True(result.Success);
        Assert.Equal(racing.Winner!.Id, result.UserId);
        Assert.Single(await _db.Users.ListAsync());
    }

    /// <summary>A user store where another request creates the person right before this request writes (and this write then fails).</summary>
    private sealed class RacingUsers(Cardex.Infrastructure.Persistence.Repositories.UserRepository inner, string objectId) : Cardex.Application.Interfaces.Repositories.IUserRepository
    {
        private bool _raced;
        public AppUser? Winner { get; private set; }

        public Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct = default) => inner.GetByIdAsync(id, ct);
        public Task<AppUser?> GetByUserNameAsync(string userName, CancellationToken ct = default) => _raced ? inner.GetByUserNameAsync(userName, ct) : Task.FromResult<AppUser?>(null);
        public Task<AppUser?> GetByEmailAsync(string email, CancellationToken ct = default) => _raced ? inner.GetByEmailAsync(email, ct) : Task.FromResult<AppUser?>(null);
        public Task<AppUser?> GetByMicrosoftObjectIdAsync(string id, CancellationToken ct = default) => _raced ? inner.GetByMicrosoftObjectIdAsync(id, ct) : Task.FromResult<AppUser?>(null);
        public Task<bool> LinkMicrosoftObjectIdAsync(Guid userId, string id, CancellationToken ct = default) => inner.LinkMicrosoftObjectIdAsync(userId, id, ct);
        public Task UnlinkMicrosoftObjectIdAsync(Guid userId, CancellationToken ct = default) => inner.UnlinkMicrosoftObjectIdAsync(userId, ct);
        public Task<IReadOnlyList<AppUser>> ListAsync(CancellationToken ct = default) => inner.ListAsync(ct);
        public Task AddIfNotExistsAsync(AppUser user, CancellationToken ct = default) => inner.AddIfNotExistsAsync(user, ct);
        public Task UpdateAsync(AppUser user, CancellationToken ct = default) => inner.UpdateAsync(user, ct);

        public async Task AddAsync(AppUser user, CancellationToken ct = default)
        {
            Winner = new AppUser { Id = Guid.NewGuid(), UserName = user.UserName, DisplayName = user.DisplayName, Email = user.Email, Role = UserRole.Requester, IsActive = true, MicrosoftObjectId = objectId };
            await inner.AddAsync(Winner, ct);
            _raced = true;
            throw new InvalidOperationException("The database refused the second write (unique index).");
        }
    }

    [Fact]
    public async Task An_account_bound_by_another_identity_while_this_sign_in_runs_is_refused_and_keeps_its_binding()
    {
        // Two first sign-ins with the same address and different identities: the other one binds the account just after this
        // one has read it (still unbound). This one must not overwrite the binding.
        var account = new AppUser { Id = Guid.NewGuid(), UserName = "eva.nova@cardex.test", DisplayName = "Eva Nova", Email = "eva.nova@cardex.test", Role = UserRole.Requester, IsActive = true };
        await _db.Users.AddAsync(account);
        var racing = new BindingRaceUsers(_db.Users, Other);
        var sut = new SignInService(_db.Codes, _db.Policy, racing, _db.Audit, new InMemoryMailSender(NullLogger<InMemoryMailSender>.Instance),
            Options.Create(_db.Options), TimeProvider.System, NullLogger<SignInService>.Instance);

        var result = await sut.SignInVerifiedAsync(Token("eva.nova@cardex.test", Eva));

        Assert.False(result.Success);
        Assert.Equal(Other, (await _db.Users.GetByIdAsync(account.Id))!.MicrosoftObjectId);
        Assert.Contains(_db.Context.AuditEntries.Where(a => a.RequestId == null).ToList(),
            a => a.Action == "Sign-in refused" && a.Detail == "the address belongs to an account bound to another Microsoft identity");
    }

    [Fact]
    public async Task The_same_identity_finishing_two_first_sign_ins_at_once_is_let_in()
    {
        var account = new AppUser { Id = Guid.NewGuid(), UserName = "eva.nova@cardex.test", DisplayName = "Eva Nova", Email = "eva.nova@cardex.test", Role = UserRole.Requester, IsActive = true };
        await _db.Users.AddAsync(account);
        var racing = new BindingRaceUsers(_db.Users, Eva);
        var sut = new SignInService(_db.Codes, _db.Policy, racing, _db.Audit, new InMemoryMailSender(NullLogger<InMemoryMailSender>.Instance),
            Options.Create(_db.Options), TimeProvider.System, NullLogger<SignInService>.Instance);

        var result = await sut.SignInVerifiedAsync(Token("eva.nova@cardex.test", Eva));

        Assert.True(result.Success);
        Assert.Equal(account.Id, result.UserId);
        Assert.Equal(Eva, (await _db.Users.GetByIdAsync(account.Id))!.MicrosoftObjectId);
    }

    /// <summary>A user store where another sign-in binds the account (to <paramref name="winner"/>) right before this one writes its binding.</summary>
    private sealed class BindingRaceUsers(Cardex.Infrastructure.Persistence.Repositories.UserRepository inner, string winner) : Cardex.Application.Interfaces.Repositories.IUserRepository
    {
        public Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct = default) => inner.GetByIdAsync(id, ct);
        public Task<AppUser?> GetByUserNameAsync(string userName, CancellationToken ct = default) => inner.GetByUserNameAsync(userName, ct);
        public Task<AppUser?> GetByEmailAsync(string email, CancellationToken ct = default) => inner.GetByEmailAsync(email, ct);
        public Task<AppUser?> GetByMicrosoftObjectIdAsync(string id, CancellationToken ct = default) => inner.GetByMicrosoftObjectIdAsync(id, ct);
        public Task UnlinkMicrosoftObjectIdAsync(Guid userId, CancellationToken ct = default) => inner.UnlinkMicrosoftObjectIdAsync(userId, ct);
        public Task<IReadOnlyList<AppUser>> ListAsync(CancellationToken ct = default) => inner.ListAsync(ct);
        public Task AddIfNotExistsAsync(AppUser user, CancellationToken ct = default) => inner.AddIfNotExistsAsync(user, ct);
        public Task AddAsync(AppUser user, CancellationToken ct = default) => inner.AddAsync(user, ct);
        public Task UpdateAsync(AppUser user, CancellationToken ct = default) => inner.UpdateAsync(user, ct);

        public async Task<bool> LinkMicrosoftObjectIdAsync(Guid userId, string id, CancellationToken ct = default)
        {
            Assert.True(await inner.LinkMicrosoftObjectIdAsync(userId, winner, ct)); // the other sign-in comes first
            return await inner.LinkMicrosoftObjectIdAsync(userId, id, ct);
        }
    }

    [Fact]
    public async Task A_deactivated_user_bound_to_an_identity_stays_refused()
    {
        await _sut.SignInVerifiedAsync(Token("eva.nova@cardex.test"));
        var user = (await _db.Users.GetByEmailAsync("eva.nova@cardex.test"))!;
        user.IsActive = false;
        await _db.Users.UpdateAsync(user);

        Assert.False((await _sut.SignInVerifiedAsync(Token("eva.nova@cardex.test"))).Success);
    }

    [Theory]
    [InlineData("", Eva)]
    [InlineData("not-an-address", Eva)]
    [InlineData("eva.nova@cardex.test", "")]
    [InlineData("eva.nova@cardex.test", "not-a-guid")]
    public async Task Something_without_a_usable_address_or_object_id_is_refused(string email, string oid) =>
        Assert.False((await _sut.SignInVerifiedAsync(Token(email, oid))).Success);

    // ── What is taken from the Microsoft token ──────────────

    [Fact]
    public void Only_the_email_claim_gives_an_address_and_there_is_no_guess_from_the_sign_in_name()
    {
        Assert.Equal("eva.nova@cardex.test", MicrosoftIdentity.EmailFrom([new Claim("email", " Eva.Nova@cardex.test ")]));
        Assert.Equal("mapped@cardex.test", MicrosoftIdentity.EmailFrom([new Claim(ClaimTypes.Email, "mapped@cardex.test")]));
        Assert.Null(MicrosoftIdentity.EmailFrom([new Claim("preferred_username", "jnovak@cardex.test"), new Claim("upn", "jnovak@cardex.test")])); // often not the mailbox address
        Assert.Null(MicrosoftIdentity.EmailFrom([new Claim("email", "not an address")]));
        Assert.Null(MicrosoftIdentity.EmailFrom([]));
    }

    [Fact]
    public void The_object_id_and_the_tenant_id_must_be_guids()
    {
        Assert.Equal(Eva, MicrosoftIdentity.ObjectIdFrom([new Claim("oid", Eva.ToUpperInvariant())]));
        Assert.Equal(Eva, MicrosoftIdentity.ObjectIdFrom([new Claim("http://schemas.microsoft.com/identity/claims/objectidentifier", Eva)]));
        Assert.Null(MicrosoftIdentity.ObjectIdFrom([new Claim("oid", "x")]));
        Assert.Null(MicrosoftIdentity.ObjectIdFrom([]));
        Assert.Equal(Tenant, MicrosoftIdentity.TenantIdFrom([new Claim("tid", Tenant)]));
    }

    [Fact]
    public void The_tenant_has_to_be_a_guid_and_has_to_match_so_a_wrong_setting_cannot_let_other_tenants_in()
    {
        Assert.True(MicrosoftIdentity.TenantMatches(Tenant, [new Claim("tid", Tenant.ToUpperInvariant())]));
        Assert.False(MicrosoftIdentity.TenantMatches(Tenant, [new Claim("tid", Guid.NewGuid().ToString())]));
        Assert.False(MicrosoftIdentity.TenantMatches(Tenant, []));
        // Not a tenant id: nothing matches, whatever the token says.
        Assert.False(MicrosoftIdentity.TenantMatches("organizations", [new Claim("tid", Tenant)]));
        Assert.False(MicrosoftIdentity.TenantMatches("cardex.test", [new Claim("tid", Tenant)]));
        Assert.False(MicrosoftIdentity.TenantMatches("", [new Claim("tid", Tenant)]));
    }

    [Theory]
    [InlineData("acct", "1", true)]
    [InlineData("acct", "0", false)]
    [InlineData("preferred_username", "jan_club.example#EXT#@club.onmicrosoft.com", true)]
    [InlineData("upn", "jan_club.example#ext#@club.onmicrosoft.com", true)]
    [InlineData("preferred_username", "jan.novak@cardex.test", false)]
    public void Guests_of_the_tenant_are_recognised(string type, string value, bool guest) =>
        Assert.Equal(guest, MicrosoftIdentity.IsGuest([new Claim(type, value)]));

    [Fact]
    public void An_identity_from_another_provider_is_a_guest_but_the_tenant_itself_is_not()
    {
        Assert.True(MicrosoftIdentity.IsGuest([new Claim("iss", "https://login.microsoftonline.com/t/v2.0"), new Claim("idp", "https://sts.windows.net/other/")]));
        Assert.False(MicrosoftIdentity.IsGuest([new Claim("iss", "https://login.microsoftonline.com/t/v2.0"), new Claim("idp", "https://login.microsoftonline.com/t/v2.0")]));
        Assert.False(MicrosoftIdentity.IsGuest([new Claim("name", "Eva")]));
    }
}
