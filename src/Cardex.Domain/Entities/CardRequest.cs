using Cardex.Domain.Enums;

namespace Cardex.Domain.Entities;

/// <summary>
/// One request (new card / change / new card after block). Once completed, the same record is the register entry of the issued card.
/// </summary>
public sealed class CardRequest
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public RequestType Type { get; set; } = RequestType.New;
    public RequestStatus Status { get; set; } = RequestStatus.New;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Guid RequesterUserId { get; set; }

    // A) Company
    public string CompanyCode { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public AccountAssignment MainAccount { get; set; } = new();
    /// <summary>Up to <see cref="MaxAssignedAccounts"/> additional accounts.</summary>
    public List<AccountAssignment> AssignedAccounts { get; set; } = [];

    // B) Holder
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Mobile { get; set; } = "";
    public string JobPosition { get; set; } = "";
    public string SupervisorName { get; set; } = "";
    public string SupervisorEmail { get; set; } = "";
    public string SupervisorPhone { get; set; } = "";
    /// <summary>
    /// The requester declares that nobody approves this card (e.g. a board member). The approver fields stay empty and the request
    /// skips the approver step; Card Office checks the declaration when processing.
    /// </summary>
    public bool NoApproverNeeded { get; set; }

    // C) Card
    public string CardTypeCode { get; set; } = "";
    public decimal WeeklyLimitCash { get; set; }
    public decimal WeeklyLimitNonCash { get; set; }
    public decimal WeeklyLimitTotal { get; set; }
    public bool ECommerce { get; set; }
    public string HeadApproverEmail { get; set; } = "";

    // Processing (filled by the processor)
    public string? CardLast4 { get; set; }
    public DateOnly? CardValidTo { get; set; }
    public DateOnly? HandoverDate { get; set; }
    public bool SalaryDeductionAgreementSigned { get; set; }
    public bool SignedByHolder { get; set; }
    public string? ProcessorNote { get; set; }
    public string? DecisionNote { get; set; }


    // Change / re-issue requests: the card (an issued New / NewAfterBlock request) this request refers to.
    // For a Change the fields above hold the REQUESTED state; the original is the target card.
    public Guid? TargetRequestId { get; set; }
    public bool BlockCard { get; set; }
    public bool ResetBankingPassword { get; set; }
    /// <summary>With BlockCard: when the block is carried out, a "new card after block" request is prepared for the holder.</summary>
    public bool IssueNewAfterBlock { get; set; }
    public LimitChangeKind? LimitChange { get; set; }
    public DateOnly? TemporaryFrom { get; set; }
    public DateOnly? TemporaryTo { get; set; }

    // Register state of an issued card (set when a block change is completed).
    public bool IsBlocked { get; set; }
    public DateOnly? BlockedAt { get; set; }

    /// <summary>True for a completed request that produced a card (New / NewAfterBlock), i.e. a register entry of a card.</summary>
    public bool IsIssuedCard => Type != RequestType.Change && Status == RequestStatus.Completed;
    public const int MaxAssignedAccounts = 4;

    public string HolderFullName => $"{FirstName} {LastName}".Trim();
}
