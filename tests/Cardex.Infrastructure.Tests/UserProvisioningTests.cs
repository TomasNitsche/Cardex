using Cardex.Application;
using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Integrations;
using Cardex.Application.Interfaces.Security;
using Cardex.Application.Services;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;
using Cardex.Infrastructure.Integrations;
using Cardex.Infrastructure.Persistence;
using Cardex.Infrastructure.Persistence.Repositories;

namespace Cardex.Infrastructure.Tests;

/// <summary>Automatic Requester accounts for directory people, the manual additions and the assignable e-commerce approver function.</summary>
public sealed class UserProvisioningTests
{
    private readonly TestDb _db = TestDb.Create();
    private UserRepository _users => _db.Users;
    private readonly RecordingAudit _audit = new();
    private readonly DirectoryStub _directory = new();
    private readonly UserProvisioningService _sut;

    public UserProvisioningTests()
    {
        foreach (var u in DevSeedData.Users()) _users.AddIfNotExistsAsync(u).GetAwaiter().GetResult();
        _sut = new UserProvisioningService(_users, _directory, _audit);
    }

    [Fact]
    public async Task A_person_known_to_the_directory_gets_a_requester_account_on_first_sight()
    {
        _directory.Add("eva.nova", "Eva", "Nová", "eva.nova@cardex.test");

        var user = await _sut.EnsureUserAsync("eva.nova");

        Assert.NotNull(user);
        Assert.Equal(UserRole.Requester, user!.Role);
        Assert.True(user.IsActive);
        Assert.False(user.IsECommerceApprover);
        Assert.Equal("Eva Nová", user.DisplayName);
        Assert.Equal(user.Id, (await _users.GetByUserNameAsync("eva.nova"))!.Id);
        Assert.Single(_audit.Entries.Where(a => a.Action == "User created"));
    }

    [Fact]
    public async Task The_second_visit_reuses_the_account_and_does_not_audit_again()
    {
        _directory.Add("eva.nova", "Eva", "Nová", "eva.nova@cardex.test");
        var first = await _sut.EnsureUserAsync("eva.nova");
        var second = await _sut.EnsureUserAsync("EVA.NOVA");

        Assert.Equal(first!.Id, second!.Id);
        Assert.Equal(DevSeedData.Users().Count + 1, (await _users.ListAsync()).Count);
    }

    [Fact]
    public async Task A_person_unknown_to_the_directory_gets_no_account()
    {
        Assert.Null(await _sut.EnsureUserAsync("nobody.here"));
        Assert.Null(await _sut.EnsureUserAsync("  "));
    }

    [Fact]
    public async Task Elevated_roles_and_deactivation_set_by_an_administrator_are_kept()
    {
        var processor = await _sut.EnsureUserAsync("marta.processor");
        Assert.Equal(UserRole.Processor, processor!.Role);

        var josef = (await _users.GetByIdAsync(DevSeedData.JosefId))!;
        josef.IsActive = false;
        await _users.UpdateAsync(josef);
        var again = await _sut.EnsureUserAsync("josef.novak");
        Assert.False(again!.IsActive);
    }

    [Fact]
    public async Task A_manually_added_person_is_not_duplicated_when_the_directory_knows_the_same_e_mail()
    {
        _directory.Add("e.nova", "Eva", "Nová", "josef.novak@cardex.test");   // same mailbox as an existing account
        Assert.Null(await _sut.EnsureUserAsync("e.nova"));
    }

    [Fact]
    public async Task Profile_falls_back_to_an_assigned_e_commerce_approver_only_when_the_directory_names_none()
    {
        var current = new TestUser();
        var requests = _db.Requests;
        var lookup = new LookupService(new FakeClubRegistryClient(), _directory, _users, requests, _audit, current, new RequestAccessService());
        _directory.Add("small.co", "Karel", "Malý", "karel.maly@small.test");
        var karel = (await _sut.EnsureUserAsync("small.co"))!;
        current.Set(karel);

        Assert.Equal("", (await lookup.GetMyProfileAsync()).HeadApproverEmail);

        var head = (await _users.GetByIdAsync(DevSeedData.HeadId))!;
        head.IsECommerceApprover = true;
        await _users.UpdateAsync(head);
        Assert.Equal(head.Email, (await lookup.GetMyProfileAsync()).HeadApproverEmail);
        Assert.Contains("E-commerce approver", (await WithUser(lookup, current, head)).Functions);

        // A directory entry wins over the assigned function.
        current.Set(karel);
        _directory.Add("small.co", "Karel", "Malý", "karel.maly@small.test", headApprover: "dir.head@cardex.test");
        Assert.Equal("dir.head@cardex.test", (await lookup.GetMyProfileAsync()).HeadApproverEmail);
    }

    private static async Task<CurrentUserDto> WithUser(LookupService lookup, TestUser current, AppUser user)
    {
        current.Set(user);
        return await lookup.GetMeAsync();
    }

    private sealed class RecordingAudit : Cardex.Application.Interfaces.Repositories.IAuditRepository
    {
        public List<AuditEntry> Entries { get; } = [];
        public Task AddAsync(AuditEntry entry, CancellationToken ct = default) { Entries.Add(entry); return Task.CompletedTask; }
        public Task<IReadOnlyList<AuditEntry>> ListByRequestAsync(Guid requestId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<AuditEntry>>([]);
        public Task<IReadOnlyList<AuditEntry>> ListDecisionsByUserAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<AuditEntry>>([]);
    }

    private sealed class DirectoryStub : IUserDirectoryClient
    {
        private readonly FakeUserDirectoryClient _fake = new();
        private readonly Dictionary<string, HolderProfileDto> _extra = new(StringComparer.OrdinalIgnoreCase);

        public void Add(string userName, string first, string last, string email, string headApprover = "") =>
            _extra[userName] = new HolderProfileDto { FirstName = first, LastName = last, Email = email, HeadApproverEmail = headApprover };

        public async Task<HolderProfileDto?> GetProfileAsync(string userName, CancellationToken ct = default) =>
            _extra.TryGetValue(userName, out var p) ? p : await _fake.GetProfileAsync(userName, ct);
    }

    private sealed class TestUser : ICurrentUserAccessor
    {
        public CurrentUserContext? Current { get; private set; }
        public CurrentUserContext GetRequired() => Current ?? throw new UnauthorizedAccessException();
        public void Set(AppUser u) => Current = new(u.Id, u.UserName, u.DisplayName, u.Email, u.Role);
    }
}
