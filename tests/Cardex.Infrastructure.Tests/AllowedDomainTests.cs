using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Security;
using Cardex.Application.Services;
using Cardex.Domain.Enums;
using Cardex.Infrastructure.Persistence;

namespace Cardex.Infrastructure.Tests;

/// <summary>Administration of the allowed e-mail domains.</summary>
public sealed class AllowedDomainTests
{
    private readonly TestUser _user = new();
    private readonly TestDb _db = TestDb.Create();
    private readonly AllowedDomainService _sut;

    public AllowedDomainTests()
    {
        _sut = new AllowedDomainService(_db.Domains, _db.Audit, _user);
        _user.Set(DevSeedData.AdminId, UserRole.Administrator);
    }

    [Fact]
    public async Task Only_an_administrator_may_manage_the_list()
    {
        _user.Set(DevSeedData.ProcessorId, UserRole.Processor);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _sut.ListAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _sut.CreateAsync(new AllowedDomainInput { Domain = "x.example", CompanyName = "X" }));
    }

    [Theory]
    [InlineData("club.example", "club.example")]
    [InlineData("  @Club.EXAMPLE ", "club.example")]
    [InlineData("mail.sub-club.co.uk", "mail.sub-club.co.uk")]
    public async Task A_domain_is_stored_in_lower_case_without_the_at_sign(string typed, string stored)
    {
        var result = await _sut.CreateAsync(new AllowedDomainInput { Domain = typed, CompanyName = "Club" });

        Assert.True(result.Success);
        Assert.Equal(stored, Assert.Single(await _sut.ListAsync(), d => d.Domain == stored).Domain);
    }

    [Theory]
    [InlineData("")]
    [InlineData("jan@club.example")]
    [InlineData("club")]
    [InlineData("fir ma.example")]
    [InlineData("-club.example")]
    public async Task A_domain_that_is_not_a_domain_is_refused(string typed)
    {
        var result = await _sut.CreateAsync(new AllowedDomainInput { Domain = typed, CompanyName = "Club" });

        Assert.False(result.Success);
        Assert.Single(await _sut.ListAsync()); // only the seeded test domain
    }

    [Fact]
    public async Task The_company_name_is_required_and_a_domain_is_listed_once()
    {
        Assert.False((await _sut.CreateAsync(new AllowedDomainInput { Domain = "club.example", CompanyName = " " })).Success);
        Assert.True((await _sut.CreateAsync(new AllowedDomainInput { Domain = "club.example", CompanyName = "Club" })).Success);

        var again = await _sut.CreateAsync(new AllowedDomainInput { Domain = "CLUB.example", CompanyName = "Other" });

        Assert.False(again.Success);
        Assert.Contains("already", again.Errors[0]);
    }

    [Fact]
    public async Task A_domain_can_be_renamed_and_deactivated_but_its_name_never_changes_and_everything_is_audited()
    {
        var id = (await _sut.CreateAsync(new AllowedDomainInput { Domain = "club.example", CompanyName = "Club" })).Id!.Value;

        var result = await _sut.UpdateAsync(id, new AllowedDomainInput { Domain = "ignored.example", CompanyName = "Club Ltd.", IsActive = false });

        Assert.True(result.Success);
        var domain = Assert.Single(await _sut.ListAsync(), d => d.Domain == "club.example");
        Assert.Equal("club.example", domain.Domain);
        Assert.Equal("Club Ltd.", domain.CompanyName);
        Assert.False(domain.IsActive);
        var actions = _db.Context.AuditEntries.Where(a => a.RequestId == null).Select(a => a.Action).ToList();
        Assert.Contains("Allowed domain added", actions);
        Assert.Contains("Allowed domain changed", actions);
    }

    private sealed class TestUser : ICurrentUserAccessor
    {
        public CurrentUserContext? Current { get; private set; }
        public CurrentUserContext GetRequired() => Current ?? throw new UnauthorizedAccessException();
        public void Set(Guid id, UserRole role) => Current = new(id, "user", "User", "user@cardex.test", role);
    }
}
