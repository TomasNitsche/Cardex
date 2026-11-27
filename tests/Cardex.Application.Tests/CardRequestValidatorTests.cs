using Cardex.Domain.Entities;

namespace Cardex.Application.Tests;

public sealed class CardRequestValidatorTests
{
    [Fact]
    public void Validate_valid_request_has_no_errors() =>
        Assert.Empty(CardRequestValidator.Validate(Valid()));

    [Fact]
    public void Validate_total_above_cash_plus_noncash_is_rejected()
    {
        var r = Valid();
        r.WeeklyLimitCash = 10_000;
        r.WeeklyLimitNonCash = 50_000;
        r.WeeklyLimitTotal = 60_001;
        Assert.Contains(CardRequestValidator.Validate(r), e => e.Contains("sum of the cash"));
    }

    [Theory]
    [InlineData("MC_EMBOSSED", 200_000, true)]
    [InlineData("MC_EMBOSSED", 200_001, false)]
    [InlineData("MC_GOLD", 500_000, true)]
    [InlineData("MC_GOLD", 500_001, false)]
    public void Validate_total_is_capped_by_card_type(string type, int total, bool valid)
    {
        var r = Valid();
        r.CardTypeCode = type;
        r.WeeklyLimitCash = total;
        r.WeeklyLimitNonCash = total;
        r.WeeklyLimitTotal = total;
        Assert.Equal(valid, CardRequestValidator.Validate(r).Count == 0);
    }

    [Fact]
    public void Validate_ecommerce_requires_approver_email()
    {
        var r = Valid();
        r.ECommerce = true;
        r.HeadApproverEmail = "";
        Assert.Contains(CardRequestValidator.Validate(r), e => e.Contains("E-commerce approver"));
    }

    [Fact]
    public void Validate_more_than_four_assigned_accounts_is_rejected()
    {
        var r = Valid();
        r.AssignedAccounts = Enumerable.Range(1, 5).Select(i => new AccountAssignment { AccountNumber = $"{i}/9900", Currency = "CZK" }).ToList();
        Assert.Contains(CardRequestValidator.Validate(r), e => e.Contains("At most 4"));
    }

    [Fact]
    public void Validate_invalid_email_is_rejected()
    {
        var r = Valid();
        r.Email = "not-an-email";
        Assert.Contains(CardRequestValidator.Validate(r), e => e.Contains("not a valid e-mail"));
    }

    private static CardRequest Valid() => new()
    {
        CompanyCode = "SPA",
        MainAccount = new() { AccountNumber = "1000101001/9900", Currency = "CZK" },
        FirstName = "Josef", LastName = "Novák", Email = "josef@cardex.test", Mobile = "+420 601 000 001", JobPosition = "Accountant",
        SupervisorName = "Pavel Miler", SupervisorEmail = "pavel@cardex.test", SupervisorPhone = "+420 601 000 002",
        CardTypeCode = "MC_EMBOSSED", WeeklyLimitCash = 20_000, WeeklyLimitNonCash = 180_000, WeeklyLimitTotal = 200_000
    };
}
