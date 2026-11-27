using Cardex.Domain.Enums;

namespace Cardex.Application.DTOs;

public sealed class AccountDto
{
    public string AccountNumber { get; set; } = "";
    public string Currency { get; set; } = "";
}

/// <summary>Writable part of a request, used for create and update.</summary>
public sealed class CardRequestInput
{
    public RequestType Type { get; set; } = RequestType.New;
    public string CompanyCode { get; set; } = "";
    public AccountDto MainAccount { get; set; } = new();
    public List<AccountDto> AssignedAccounts { get; set; } = [];
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Mobile { get; set; } = "";
    public string JobPosition { get; set; } = "";
    public string SupervisorName { get; set; } = "";
    public string SupervisorEmail { get; set; } = "";
    public string SupervisorPhone { get; set; } = "";
    /// <summary>The requester declares that nobody approves this card (e.g. a board member); the approver fields are then ignored.</summary>
    public bool NoApproverNeeded { get; set; }
    public string CardTypeCode { get; set; } = "";
    public decimal WeeklyLimitCash { get; set; }
    public decimal WeeklyLimitNonCash { get; set; }
    public decimal WeeklyLimitTotal { get; set; }
    public bool ECommerce { get; set; }
    public string HeadApproverEmail { get; set; } = "";
    /// <summary>Change / NewAfterBlock only (create): the issued card the request refers to.</summary>
    public Guid? TargetRequestId { get; set; }
    public bool BlockCard { get; set; }
    public bool ResetBankingPassword { get; set; }
    public bool IssueNewAfterBlock { get; set; }
    public LimitChangeKind? LimitChange { get; set; }
    public DateOnly? TemporaryFrom { get; set; }
    public DateOnly? TemporaryTo { get; set; }
    /// <summary>When true the request is sent to approval right away, otherwise it is kept as "New request".</summary>
    public bool Submit { get; set; }
}

public sealed class CardRequestRow
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public RequestType Type { get; set; }
    public RequestStatus Status { get; set; }
    public string StatusLabel { get; set; } = "";
    public string TypeLabel { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string CompanyName { get; set; } = "";
    public string HolderName { get; set; } = "";
    public string CardTypeName { get; set; } = "";
    public decimal WeeklyLimitTotal { get; set; }
    public string? CardLast4 { get; set; }
    public bool IsIssued { get; set; }
    public RequestLane Lane { get; set; }
    public bool IsBlocked { get; set; }
    public Guid? TargetRequestId { get; set; }
    /// <summary>The requester may file a change / block for this card.</summary>
    public bool CanChange { get; set; }
    /// <summary>Where the request is and what happens next, in one sentence.</summary>
    public string NextText { get; set; } = "";
    /// <summary>The card is blocked and no new-card-after-block request exists yet.</summary>
    public bool CanReissue { get; set; }
    public bool CanEdit { get; set; }
}

public sealed class CardRequestDetail
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public RequestType Type { get; set; }
    public RequestStatus Status { get; set; }
    public string StatusLabel { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Guid RequesterUserId { get; set; }
    /// <summary>Who filed the request when it was not the card holder (an assistant); null otherwise.</summary>
    public string? FiledByName { get; set; }
    public string CompanyCode { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public AccountDto MainAccount { get; set; } = new();
    public List<AccountDto> AssignedAccounts { get; set; } = [];
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Mobile { get; set; } = "";
    public string JobPosition { get; set; } = "";
    public string SupervisorName { get; set; } = "";
    public string SupervisorEmail { get; set; } = "";
    public string SupervisorPhone { get; set; } = "";
    /// <summary>The requester declares that nobody approves this card (e.g. a board member); the approver fields are then ignored.</summary>
    public bool NoApproverNeeded { get; set; }
    public string CardTypeCode { get; set; } = "";
    public string CardTypeName { get; set; } = "";
    public decimal WeeklyLimitCash { get; set; }
    public decimal WeeklyLimitNonCash { get; set; }
    public decimal WeeklyLimitTotal { get; set; }
    public bool ECommerce { get; set; }
    public string HeadApproverEmail { get; set; } = "";
    public string? CardLast4 { get; set; }
    public DateOnly? CardValidTo { get; set; }
    public DateOnly? HandoverDate { get; set; }
    public bool SalaryDeductionAgreementSigned { get; set; }
    public bool SignedByHolder { get; set; }
    public string? ProcessorNote { get; set; }
    public string? DecisionNote { get; set; }
    public Guid? TargetRequestId { get; set; }
    public int? TargetNumber { get; set; }
    public bool BlockCard { get; set; }
    public bool ResetBankingPassword { get; set; }
    public bool IssueNewAfterBlock { get; set; }
    public LimitChangeKind? LimitChange { get; set; }
    public DateOnly? TemporaryFrom { get; set; }
    public DateOnly? TemporaryTo { get; set; }
    public bool IsBlocked { get; set; }
    public DateOnly? BlockedAt { get; set; }
    /// <summary>Change requests: what differs between the card and the request (original vs requested).</summary>
    public List<ChangeLineDto> ChangeLines { get; set; } = [];
    public List<ProgressStepDto> Progress { get; set; } = [];
    public string NextText { get; set; } = "";
    public bool CanEdit { get; set; }
    public bool CanApprove { get; set; }
    public bool CanProcess { get; set; }
    public List<DocumentDto> Documents { get; set; } = [];
    public List<AuditDto> History { get; set; } = [];
}

public sealed record ChangeLineDto(string Field, string Original, string Requested);

public sealed class DocumentDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = "";
    public long SizeBytes { get; set; }
    public string UploadedByName { get; set; } = "";
    public DateTime UploadedAt { get; set; }
}

public sealed class AuditDto
{
    public DateTime At { get; set; }
    public string UserName { get; set; } = "";
    public string Action { get; set; } = "";
    public string? Detail { get; set; }
}

/// <summary>One decision the current user made as an approver (history of the Approvals screen).</summary>
public sealed class ApprovalHistoryRow
{
    public Guid RequestId { get; set; }
    public int Number { get; set; }
    public DateTime DecidedAt { get; set; }
    /// <summary>"Approved", "Rejected" or "Returned for completion".</summary>
    public string Decision { get; set; } = "";
    public string? Note { get; set; }
    public string HolderName { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string CardTypeName { get; set; } = "";
    public decimal WeeklyLimitTotal { get; set; }
    public RequestStatus CurrentStatus { get; set; }
    /// <summary>Where the request is now — it may have moved on since the decision.</summary>
    public string CurrentStatusLabel { get; set; } = "";
    /// <summary>The approver can still open the request (they are still named on it).</summary>
    public bool CanOpen { get; set; }
}

public sealed class DecisionInput
{
    public string? Note { get; set; }
}

/// <summary>Data added by the processor (admin screen).</summary>
public sealed class ProcessingInput
{
    public string? CardLast4 { get; set; }
    public DateOnly? CardValidTo { get; set; }
    public DateOnly? HandoverDate { get; set; }
    public bool SalaryDeductionAgreementSigned { get; set; }
    public bool SignedByHolder { get; set; }
    public string? ProcessorNote { get; set; }
    /// <summary>Send the approved request (after the processor's check) to the bank by mail; it is never sent automatically.</summary>
    public bool SendToBank { get; set; }
    /// <summary>The mail to the bank failed and the processor sent the request to the bank themselves: record it as sent.</summary>
    public bool MarkSentByHand { get; set; }
    /// <summary>Record that the bank's paper documents arrived and wait for the holder's signature (approved or sent requests).</summary>
    public bool MarkAwaitingSignature { get; set; }
    /// <summary>Mark the request as completed (card issued and handed over).</summary>
    public bool Complete { get; set; }
}

public sealed class ServiceResult
{
    public bool Success => Errors.Count == 0;
    public List<string> Errors { get; set; } = [];
    public Guid? Id { get; set; }

    public static ServiceResult Ok(Guid? id = null) => new() { Id = id };
    public static ServiceResult Fail(params string[] errors) => new() { Errors = [.. errors] };
    public static ServiceResult Fail(IEnumerable<string> errors) => new() { Errors = [.. errors] };
}

public enum StepState { Done, Current, Upcoming, Failed }

/// <summary>One phase on the road of a request (shown as a bubble).</summary>
public sealed record ProgressStepDto(string Label, string? Who, DateTime? At, StepState State);

/// <summary>Which "lane" of the register a row belongs to — drives colors, ordering and the quick filters of the processor grid.</summary>
public enum RequestLane
{
    /// <summary>Approved, sent to the bank or waiting for signature: the processor has to act (check and send, card issue and handover, or the change).</summary>
    ToProcess = 0,
    /// <summary>Not yet approved (draft, returned, waiting for supervisor or e-commerce approver) — nothing to do for the processor yet.</summary>
    InApproval = 1,
    Issued = 2,
    Blocked = 3,
    /// <summary>Finished without a card: rejected requests and completed changes.</summary>
    Closed = 4
}
