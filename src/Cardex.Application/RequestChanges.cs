using Cardex.Application.DTOs;
using Cardex.Domain.Enums;

namespace Cardex.Application;

/// <summary>Original-vs-requested comparison and the rules for change requests. Pure, no I/O.</summary>
public static class RequestChanges
{
    /// <summary>Fields that differ between the card (original) and the change request (requested).</summary>
    public static List<ChangeLineDto> Diff(CardRequestInput original, CardRequestInput requested)
    {
        var lines = new List<ChangeLineDto>();
        void Add(string field, string? from, string? to)
        {
            if (!string.Equals(from?.Trim() ?? "", to?.Trim() ?? "", StringComparison.Ordinal))
                lines.Add(new ChangeLineDto(field, Show(from), Show(to)));
        }

        Add("First name", original.FirstName, requested.FirstName);
        Add("Last name", original.LastName, requested.LastName);
        Add("E-mail", original.Email, requested.Email);
        Add("Mobile", original.Mobile, requested.Mobile);
        Add("Job position", original.JobPosition, requested.JobPosition);
        Add("Main account", Account(original.MainAccount), Account(requested.MainAccount));
        for (var i = 0; i < Math.Max(original.AssignedAccounts.Count, requested.AssignedAccounts.Count); i++)
        {
            Add($"Assigned account {i + 1}",
                i < original.AssignedAccounts.Count ? Account(original.AssignedAccounts[i]) : "",
                i < requested.AssignedAccounts.Count ? Account(requested.AssignedAccounts[i]) : "");
        }
        Add("Approver name", original.SupervisorName, requested.SupervisorName);
        Add("Approver e-mail", original.SupervisorEmail, requested.SupervisorEmail);
        Add("Approver phone", original.SupervisorPhone, requested.SupervisorPhone);
        Add("No approver needed", original.NoApproverNeeded ? "Yes" : "No", requested.NoApproverNeeded ? "Yes" : "No");
        Add("Weekly limit — cash", original.WeeklyLimitCash.ToString("N0"), requested.WeeklyLimitCash.ToString("N0"));
        Add("Weekly limit — non-cash", original.WeeklyLimitNonCash.ToString("N0"), requested.WeeklyLimitNonCash.ToString("N0"));
        Add("Weekly limit — total", original.WeeklyLimitTotal.ToString("N0"), requested.WeeklyLimitTotal.ToString("N0"));
        Add("E-commerce", original.ECommerce ? "Yes" : "No", requested.ECommerce ? "Yes" : "No");
        Add("E-commerce approver", original.HeadApproverEmail, requested.HeadApproverEmail);
        return lines;
    }

    public static bool LimitsDiffer(CardRequestInput original, CardRequestInput requested) =>
        original.WeeklyLimitCash != requested.WeeklyLimitCash
        || original.WeeklyLimitNonCash != requested.WeeklyLimitNonCash
        || original.WeeklyLimitTotal != requested.WeeklyLimitTotal;

    /// <summary>Rules specific to a change request, on top of the full-data validation. Empty list when valid.</summary>
    public static List<string> Validate(CardRequestInput original, CardRequestInput requested, DateOnly today)
    {
        var errors = new List<string>();
        var diff = Diff(original, requested);

        if (!requested.BlockCard && !requested.ResetBankingPassword && diff.Count == 0)
            errors.Add("Nothing to change — modify a value, block the card or request a password reset.");

        if (requested.IssueNewAfterBlock && !requested.BlockCard)
            errors.Add("\"Issue a new card after the block\" only makes sense together with blocking the card.");

        if (LimitsDiffer(original, requested))
        {
            if (requested.LimitChange is null)
                errors.Add("Choose whether the limit change is permanent or temporary.");
            else if (requested.LimitChange == LimitChangeKind.Temporary)
            {
                if (requested.TemporaryFrom is null || requested.TemporaryTo is null)
                    errors.Add("A temporary limit change needs a start and an end date.");
                else if (requested.TemporaryTo < requested.TemporaryFrom)
                    errors.Add("The end of a temporary limit change cannot be before its start.");
                else if (requested.TemporaryTo < today)
                    errors.Add("The end of a temporary limit change cannot be in the past.");
            }
        }

        return errors;
    }

    private static string Account(AccountDto a) =>
        string.IsNullOrWhiteSpace(a.AccountNumber) ? "" : $"{a.AccountNumber} ({a.Currency})";

    private static string Show(string? value) => string.IsNullOrWhiteSpace(value) ? "—" : value.Trim();
}
