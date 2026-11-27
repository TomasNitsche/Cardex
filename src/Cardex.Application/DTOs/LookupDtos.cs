namespace Cardex.Application.DTOs;

public sealed record CompanyDto(string Code, string Name);
public sealed record BankAccountDto(string AccountNumber, string Currency, bool IsCardAccount);
public sealed record CardTypeDto(string Code, string Name, decimal MaxTotalLimit, decimal DefaultCash, decimal DefaultNonCash, decimal DefaultTotal);

/// <summary>Everything the new-request form can prefill about the current user.</summary>
public sealed class HolderProfileDto
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Mobile { get; set; } = "";
    public string JobPosition { get; set; } = "";
    public string CompanyCode { get; set; } = "";
    public string SupervisorName { get; set; } = "";
    public string SupervisorEmail { get; set; } = "";
    public string SupervisorPhone { get; set; } = "";
    /// <summary>E-commerce approver for the user's company.</summary>
    public string HeadApproverEmail { get; set; } = "";
}

public sealed class CurrentUserDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public int PendingApprovals { get; set; }
    /// <summary>The administrator-assigned assistant function: the person files requests for other card holders.</summary>
    public bool IsAssistant { get; set; }
    /// <summary>The person has decided on at least one request as an approver — keeps the Approvals menu entry once they have been an approver.</summary>
    public bool HasApprovalHistory { get; set; }
    /// <summary>Functions the person has (not roles): "Approver" and "E-commerce approver" because requests name them, "Assistant" assigned by an administrator.</summary>
    public List<string> Functions { get; set; } = [];
    /// <summary>Role plus functions, e.g. "Requester · Approver" (shown in the top bar).</summary>
    public string Title { get; set; } = "";
}
