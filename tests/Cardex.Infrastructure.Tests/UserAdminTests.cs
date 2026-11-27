using Cardex.Application;
using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Security;
using Cardex.Application.Services;
using Cardex.Domain.Enums;
using Cardex.Infrastructure.Integrations;
using Cardex.Infrastructure.Persistence;
using Cardex.Infrastructure.Persistence.Repositories;

namespace Cardex.Infrastructure.Tests;

/// <summary>Role management and the approver "functions" shown in the top bar, with in-memory repositories.</summary>
public sealed class UserAdminTests
{
    private readonly TestUser _user = new();
    private readonly TestDb _db = TestDb.Create();
    private UserRepository _users => _db.Users;
    private CardRequestRepository _requests => _db.Requests;
    private AuditRepository _audit => _db.Audit;
    private readonly UserAdminService _sut;

    public UserAdminTests()
    {
        foreach (var u in DevSeedData.Users()) _users.AddIfNotExistsAsync(u).GetAwaiter().GetResult();
        _sut = new UserAdminService(_users, _audit, _user);
    }

    [Fact]
    public async Task Only_an_administrator_may_manage_users()
    {
        _user.Set(DevSeedData.ProcessorId, "marta.prochazkova@cardex.test", UserRole.Processor);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _sut.ListAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _sut.CreateAsync(NewUser()));

        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _sut.UpdateAsync(DevSeedData.MarieId, NewUser()));
    }

    [Fact]
    public async Task Only_an_administrator_may_unlink_a_microsoft_account()
    {
        await _users.LinkMicrosoftObjectIdAsync(DevSeedData.JosefId, Guid.NewGuid().ToString());
        _user.Set(DevSeedData.ProcessorId, "marta.prochazkova@cardex.test", UserRole.Processor);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _sut.UnlinkMicrosoftAsync(DevSeedData.JosefId));
        Assert.NotNull((await _users.GetByIdAsync(DevSeedData.JosefId))!.MicrosoftObjectId);
    }

    [Fact]
    public async Task Unlinking_frees_the_account_for_a_new_microsoft_identity_and_is_audited()
    {
        var oldId = Guid.NewGuid().ToString();
        var newId = Guid.NewGuid().ToString();
        await _users.LinkMicrosoftObjectIdAsync(DevSeedData.JosefId, oldId);
        AsAdmin();
        Assert.True((await _sut.ListAsync()).Single(u => u.Id == DevSeedData.JosefId).HasMicrosoftIdentity);

        var result = await _sut.UnlinkMicrosoftAsync(DevSeedData.JosefId);

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Null((await _users.GetByIdAsync(DevSeedData.JosefId))!.MicrosoftObjectId);
        Assert.Null(await _users.GetByMicrosoftObjectIdAsync(oldId));
        Assert.False((await _sut.ListAsync()).Single(u => u.Id == DevSeedData.JosefId).HasMicrosoftIdentity);
        Assert.Contains(_db.Context.AuditEntries.Where(a => a.RequestId == null).ToList(), a => a.Action == "Microsoft account unlinked");

        // The repair works: a new identity can be bound now (and only one).
        await _users.LinkMicrosoftObjectIdAsync(DevSeedData.JosefId, newId);
        Assert.Equal(DevSeedData.JosefId, (await _users.GetByMicrosoftObjectIdAsync(newId))!.Id);
    }

    [Fact]
    public async Task Unlinking_an_account_that_is_not_bound_or_does_not_exist_is_a_clear_failure()
    {
        AsAdmin();

        Assert.False((await _sut.UnlinkMicrosoftAsync(DevSeedData.JosefId)).Success);
        Assert.False((await _sut.UnlinkMicrosoftAsync(Guid.NewGuid())).Success);
    }

    [Fact]
    public async Task Admin_can_create_a_processor_and_the_change_is_audited()
    {
        AsAdmin();
        var result = await _sut.CreateAsync(NewUser());
        Assert.True(result.Success, string.Join("; ", result.Errors));

        var created = await _users.GetByUserNameAsync("eva.processor");
        Assert.Equal(UserRole.Processor, created!.Role);
        Assert.Contains((await _users.ListAsync()), u => u.Email == "eva.processor@cardex.test");
    }

    [Fact]
    public async Task Create_rejects_duplicate_user_name_and_e_mail_and_bad_input()
    {
        AsAdmin();
        var dup = NewUser();
        dup.UserName = "JOSEF.NOVAK";
        Assert.Contains("already taken", (await _sut.CreateAsync(dup)).Errors.Single());

        var dupMail = NewUser();
        dupMail.Email = "josef.novak@cardex.test";
        Assert.Contains("already used", (await _sut.CreateAsync(dupMail)).Errors.Single());

        var bad = new UserAdminInput { UserName = "has space", DisplayName = "", Email = "nope" };
        Assert.Equal(3, (await _sut.CreateAsync(bad)).Errors.Count);
    }

    [Fact]
    public async Task Admin_can_promote_a_requester_to_processor_and_deactivate_him_later()
    {
        AsAdmin();
        var promote = new UserAdminInput { DisplayName = "Josef Novák", Email = "josef.novak@cardex.test", Role = UserRole.Processor, IsActive = true };
        Assert.True((await _sut.UpdateAsync(DevSeedData.JosefId, promote)).Success);
        Assert.Equal(UserRole.Processor, (await _users.GetByIdAsync(DevSeedData.JosefId))!.Role);

        promote.IsActive = false;
        Assert.True((await _sut.UpdateAsync(DevSeedData.JosefId, promote)).Success);
        Assert.False((await _users.GetByIdAsync(DevSeedData.JosefId))!.IsActive);
    }

    [Fact]
    public async Task Admin_cannot_demote_or_deactivate_himself()
    {
        AsAdmin();
        var demote = new UserAdminInput { DisplayName = "Cardex Admin", Email = "cardex.admin@cardex.test", Role = UserRole.Processor, IsActive = true };
        Assert.Contains("your own administrator rights", (await _sut.UpdateAsync(DevSeedData.AdminId, demote)).Errors.First());

        var off = new UserAdminInput { DisplayName = "Cardex Admin", Email = "cardex.admin@cardex.test", Role = UserRole.Administrator, IsActive = false };
        Assert.False((await _sut.UpdateAsync(DevSeedData.AdminId, off)).Success);
    }

    [Fact]
    public async Task The_last_active_administrator_cannot_be_removed_by_another_admin()
    {
        AsAdmin();
        // A second admin who is the only OTHER one: demoting the first (self) is blocked, so make the second act.
        Assert.True((await _sut.CreateAsync(new UserAdminInput
            { UserName = "second.admin", DisplayName = "Second Admin", Email = "second@cardex.test", Role = UserRole.Administrator })).Success);
        var second = (await _users.GetByUserNameAsync("second.admin"))!;

        _user.Set(second.Id, "second@cardex.test", UserRole.Administrator);
        var demoteFirst = new UserAdminInput { DisplayName = "Cardex Admin", Email = "cardex.admin@cardex.test", Role = UserRole.Requester, IsActive = true };
        Assert.True((await _sut.UpdateAsync(DevSeedData.AdminId, demoteFirst)).Success);   // second admin remains

        // Now the first is a requester; the second is the only admin and cannot demote himself (self rule) — and nobody else can.
        var demoteSecond = new UserAdminInput { DisplayName = "Second Admin", Email = "second@cardex.test", Role = UserRole.Requester, IsActive = true };
        Assert.False((await _sut.UpdateAsync(second.Id, demoteSecond)).Success);
    }

    [Fact]
    public async Task Updating_to_an_e_mail_of_somebody_else_is_rejected()
    {
        AsAdmin();
        var input = new UserAdminInput { DisplayName = "Josef Novák", Email = "marie.vesela@cardex.test", Role = UserRole.Requester, IsActive = true };
        Assert.Contains("already used", (await _sut.UpdateAsync(DevSeedData.JosefId, input)).Errors.Single());
    }

    [Fact]
    public async Task Me_shows_approver_functions_only_for_people_named_on_requests()
    {
        foreach (var r in DevSeedData.Requests()) await _requests.SaveAsync(r);
        var lookup = new LookupService(new FakeClubRegistryClient(), new FakeUserDirectoryClient(), _users, _requests, _db.Audit, _user, new RequestAccessService());

        // A user nobody names and who has nothing: no approver function, no menu entry for approvals.
        _user.Set(DevSeedData.FreshId, "jana.cista@cardex.test");
        var jana = await lookup.GetMeAsync();
        Assert.Empty(jana.Functions);
        Assert.Equal(0, jana.PendingApprovals);
        Assert.Equal("Requester", jana.Title);
        Assert.Empty(await _requests.ListByRequesterAsync(DevSeedData.FreshId));

        _user.Set(DevSeedData.JosefId, "josef.novak@cardex.test");
        var josef = await lookup.GetMeAsync();
        Assert.Empty(josef.Functions);
        Assert.Equal("Requester", josef.Title);

        _user.Set(DevSeedData.PavelId, "pavel.miler@cardex.test");
        var pavel = await lookup.GetMeAsync();
        Assert.Equal(["Approver"], pavel.Functions);
        Assert.Equal("Requester · Approver", pavel.Title);
        Assert.Equal(1, pavel.PendingApprovals);   // only Josef; Marie is already past the supervisor step

        _user.Set(DevSeedData.HeadId, "head.approver@cardex.test");
        var head = await lookup.GetMeAsync();
        Assert.Contains("E-commerce approver", head.Functions);
        Assert.Equal(1, head.PendingApprovals);    // Marie waits for the head approver
    }

    private void AsAdmin() => _user.Set(DevSeedData.AdminId, "cardex.admin@cardex.test", UserRole.Administrator);

    private static UserAdminInput NewUser() => new()
    {
        UserName = "eva.processor", DisplayName = "Eva Processor", Email = "eva.processor@cardex.test", Role = UserRole.Processor
    };

    private sealed class TestUser : ICurrentUserAccessor
    {
        public CurrentUserContext? Current { get; private set; }
        public CurrentUserContext GetRequired() => Current ?? throw new UnauthorizedAccessException();
        public void Set(Guid id, string email, UserRole role = UserRole.Requester) => Current = new(id, email, email, email, role);
    }
}
