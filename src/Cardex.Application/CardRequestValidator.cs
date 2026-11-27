using System.Net.Mail;
using Cardex.Domain.Entities;

namespace Cardex.Application;

public static class CardRequestValidator
{
    /// <summary>Mandatory-field and limit rules. Returns an empty list when valid.</summary>
    public static List<string> Validate(CardRequest r)
    {
        var errors = new List<string>();

        Required(errors, r.CompanyCode, "Company");
        Required(errors, r.MainAccount.AccountNumber, "Main account");
        Required(errors, r.FirstName, "First name");
        Required(errors, r.LastName, "Last name");
        Required(errors, r.Mobile, "Mobile");
        Required(errors, r.JobPosition, "Job position");
        // The approver may be anybody the requester names (they answer for the choice); none when they declare none is needed.
        if (!r.NoApproverNeeded)
        {
            Required(errors, r.SupervisorName, "Approver name");
            Required(errors, r.SupervisorPhone, "Approver phone");
        }

        Email(errors, r.Email, "E-mail");
        if (!r.NoApproverNeeded) Email(errors, r.SupervisorEmail, "Approver e-mail");

        if (r.AssignedAccounts.Count > CardRequest.MaxAssignedAccounts)
            errors.Add($"At most {CardRequest.MaxAssignedAccounts} assigned accounts are allowed.");

        var cardType = CardTypeCatalog.Find(r.CardTypeCode);
        if (cardType is null)
        {
            errors.Add("Card type is required.");
        }
        else
        {
            if (r.WeeklyLimitCash < 0 || r.WeeklyLimitNonCash < 0 || r.WeeklyLimitTotal <= 0)
                errors.Add("Weekly limits must be positive numbers.");
            if (r.WeeklyLimitTotal > r.WeeklyLimitCash + r.WeeklyLimitNonCash)
                errors.Add("Total weekly limit cannot exceed the sum of the cash and non-cash limits.");
            if (r.WeeklyLimitTotal > cardType.MaxTotalLimit)
                errors.Add($"Total weekly limit cannot exceed {cardType.MaxTotalLimit:N0} for {cardType.Name}.");
        }

        if (r.ECommerce)
            Email(errors, r.HeadApproverEmail, "E-commerce approver e-mail");

        // Nobody approves their own card.
        if (!r.NoApproverNeeded && Same(r.SupervisorEmail, r.Email))
            errors.Add("The approver cannot be the card holder.");
        if (r.ECommerce && Same(r.HeadApproverEmail, r.Email))
            errors.Add("The e-commerce approver cannot be the card holder.");

        return errors;
    }

    private static bool Same(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && string.Equals(a.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static void Required(List<string> errors, string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) errors.Add($"{field} is required.");
    }

    private static void Email(List<string> errors, string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) { errors.Add($"{field} is required."); return; }
        if (!MailAddress.TryCreate(value, out _)) errors.Add($"{field} is not a valid e-mail address.");
    }
}
