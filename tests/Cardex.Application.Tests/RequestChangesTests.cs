using Cardex.Application.DTOs;
using Cardex.Domain.Enums;

namespace Cardex.Application.Tests;

public sealed class RequestChangesTests
{
    private static readonly DateOnly Today = new(2026, 10, 7);

    [Fact]
    public void Diff_lists_only_changed_fields()
    {
        var requested = Card();
        requested.Mobile = "+420 777 000 000";
        requested.WeeklyLimitTotal = 100_000;

        var lines = RequestChanges.Diff(Card(), requested);

        Assert.Equal(["Mobile", "Weekly limit — total"], lines.Select(l => l.Field));
        Assert.Equal("+420 777 000 000", lines[0].Requested);
    }

    [Fact]
    public void Diff_detects_a_cancelled_assigned_account()
    {
        var original = Card();
        original.AssignedAccounts = [new() { AccountNumber = "A1/9900", Currency = "EUR" }];
        var requested = Card();

        var line = Assert.Single(RequestChanges.Diff(original, requested));
        Assert.Equal("Assigned account 1", line.Field);
        Assert.Equal("—", line.Requested);
    }

    [Fact]
    public void Validate_rejects_a_change_that_changes_nothing() =>
        Assert.Contains(RequestChanges.Validate(Card(), Card(), Today), e => e.Contains("Nothing to change"));

    [Fact]
    public void Validate_accepts_a_plain_block()
    {
        var requested = Card();
        requested.BlockCard = true;
        Assert.Empty(RequestChanges.Validate(Card(), requested, Today));
    }

    [Fact]
    public void Validate_new_card_after_block_requires_a_block()
    {
        var requested = Card();
        requested.IssueNewAfterBlock = true;
        requested.ResetBankingPassword = true;
        Assert.Contains(RequestChanges.Validate(Card(), requested, Today), e => e.Contains("together with blocking"));
    }

    [Fact]
    public void Validate_limit_change_needs_a_kind()
    {
        var requested = Card();
        requested.WeeklyLimitTotal = 100_000;
        Assert.Contains(RequestChanges.Validate(Card(), requested, Today), e => e.Contains("permanent or temporary"));
    }

    [Theory]
    [InlineData("2026-10-10", "2026-10-20", true)]
    [InlineData("2026-10-10", "2026-10-10", true)]
    [InlineData("2026-10-20", "2026-10-10", false)]   // ends before it starts
    [InlineData("2026-09-01", "2026-09-30", false)]   // already over
    public void Validate_temporary_limit_dates(string from, string to, bool valid)
    {
        var requested = Card();
        requested.WeeklyLimitTotal = 100_000;
        requested.LimitChange = LimitChangeKind.Temporary;
        requested.TemporaryFrom = DateOnly.Parse(from);
        requested.TemporaryTo = DateOnly.Parse(to);
        Assert.Equal(valid, RequestChanges.Validate(Card(), requested, Today).Count == 0);
    }

    [Fact]
    public void Validate_temporary_limit_without_dates_is_rejected()
    {
        var requested = Card();
        requested.WeeklyLimitTotal = 100_000;
        requested.LimitChange = LimitChangeKind.Temporary;
        Assert.Contains(RequestChanges.Validate(Card(), requested, Today), e => e.Contains("start and an end date"));
    }

    private static CardRequestInput Card() => new()
    {
        Type = RequestType.Change,
        CompanyCode = "SPA",
        MainAccount = new() { AccountNumber = "1000101001/9900", Currency = "CZK" },
        FirstName = "Josef", LastName = "Novák", Email = "josef.novak@cardex.test", Mobile = "+420 601 000 001", JobPosition = "Accountant",
        SupervisorName = "Pavel Miler", SupervisorEmail = "pavel.miler@cardex.test", SupervisorPhone = "+420 601 000 002",
        CardTypeCode = "MC_EMBOSSED", WeeklyLimitCash = 20_000, WeeklyLimitNonCash = 180_000, WeeklyLimitTotal = 200_000
    };
}
