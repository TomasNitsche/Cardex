using Cardex.Application.DTOs;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;

namespace Cardex.Application.Mappings;

public static class CardRequestMapper
{
    public static CardRequestRow ToRow(CardRequest r, bool canEdit) => new()
    {
        Id = r.Id,
        Number = r.Number,
        Type = r.Type,
        Status = r.Status,
        StatusLabel = RequestWorkflow.Label(r.Status),
        TypeLabel = RequestWorkflow.Label(r.Type),
        CreatedAt = r.CreatedAt,
        UpdatedAt = r.UpdatedAt,
        CompanyName = r.CompanyName,
        HolderName = r.HolderFullName,
        CardTypeName = CardTypeCatalog.Find(r.CardTypeCode)?.Name ?? r.CardTypeCode,
        WeeklyLimitTotal = r.WeeklyLimitTotal,
        CardLast4 = r.CardLast4,
        IsIssued = r.IsIssuedCard,
        Lane = RequestWorkflow.LaneOf(r),
        IsBlocked = r.IsBlocked,
        TargetRequestId = r.TargetRequestId,
        NextText = RequestProgress.NextText(r),
        CanEdit = canEdit
    };

    public static CardRequestDetail ToDetail(CardRequest r, bool canEdit, bool canApprove, bool canProcess,
        IEnumerable<RequestDocument> documents, IEnumerable<AuditEntry> history,
        int? targetNumber = null, IEnumerable<ChangeLineDto>? changeLines = null) => new()
    {
        Id = r.Id,
        Number = r.Number,
        Type = r.Type,
        Status = r.Status,
        StatusLabel = RequestWorkflow.Label(r.Status),
        CreatedAt = r.CreatedAt,
        UpdatedAt = r.UpdatedAt,
        RequesterUserId = r.RequesterUserId,
        CompanyCode = r.CompanyCode,
        CompanyName = r.CompanyName,
        MainAccount = ToDto(r.MainAccount),
        AssignedAccounts = r.AssignedAccounts.Select(ToDto).ToList(),
        FirstName = r.FirstName,
        LastName = r.LastName,
        Email = r.Email,
        Mobile = r.Mobile,
        JobPosition = r.JobPosition,
        SupervisorName = r.SupervisorName,
        SupervisorEmail = r.SupervisorEmail,
        SupervisorPhone = r.SupervisorPhone,
        NoApproverNeeded = r.NoApproverNeeded,
        CardTypeCode = r.CardTypeCode,
        CardTypeName = CardTypeCatalog.Find(r.CardTypeCode)?.Name ?? r.CardTypeCode,
        WeeklyLimitCash = r.WeeklyLimitCash,
        WeeklyLimitNonCash = r.WeeklyLimitNonCash,
        WeeklyLimitTotal = r.WeeklyLimitTotal,
        ECommerce = r.ECommerce,
        HeadApproverEmail = r.HeadApproverEmail,
        CardLast4 = r.CardLast4,
        CardValidTo = r.CardValidTo,
        HandoverDate = r.HandoverDate,
        SalaryDeductionAgreementSigned = r.SalaryDeductionAgreementSigned,
        SignedByHolder = r.SignedByHolder,
        ProcessorNote = r.ProcessorNote,
        DecisionNote = r.DecisionNote,
        TargetRequestId = r.TargetRequestId,
        TargetNumber = targetNumber,
        BlockCard = r.BlockCard,
        ResetBankingPassword = r.ResetBankingPassword,
        IssueNewAfterBlock = r.IssueNewAfterBlock,
        LimitChange = r.LimitChange,
        TemporaryFrom = r.TemporaryFrom,
        TemporaryTo = r.TemporaryTo,
        IsBlocked = r.IsBlocked,
        BlockedAt = r.BlockedAt,
        ChangeLines = (changeLines ?? []).ToList(),
        NextText = RequestProgress.NextText(r),
        CanEdit = canEdit,
        CanApprove = canApprove,
        CanProcess = canProcess,
        Documents = documents.OrderBy(d => d.UploadedAt).Select(d => new DocumentDto
        {
            Id = d.Id, FileName = d.FileName, SizeBytes = d.SizeBytes, UploadedByName = d.UploadedByName, UploadedAt = d.UploadedAt
        }).ToList(),
        History = history.OrderBy(h => h.At).Select(h => new AuditDto
        {
            At = h.At, UserName = h.UserName, Action = h.Action, Detail = h.Detail
        }).ToList()
    };

    /// <summary>Copies the writable fields of the input onto the entity (identity, status and processing data untouched).</summary>
    public static void Apply(CardRequestInput input, CardRequest r)
    {
        r.CompanyCode = input.CompanyCode.Trim();
        r.MainAccount = ToEntity(input.MainAccount);
        r.AssignedAccounts = input.AssignedAccounts
            .Where(a => !string.IsNullOrWhiteSpace(a.AccountNumber))
            .Select(ToEntity).ToList();
        r.FirstName = input.FirstName.Trim();
        r.LastName = input.LastName.Trim();
        r.Email = input.Email.Trim();
        r.Mobile = input.Mobile.Trim();
        r.JobPosition = input.JobPosition.Trim();
        // Without an approver (declared by the requester) nobody is named, so nobody gets an approval right from the request.
        r.NoApproverNeeded = input.NoApproverNeeded;
        r.SupervisorName = input.NoApproverNeeded ? "" : input.SupervisorName.Trim();
        r.SupervisorEmail = input.NoApproverNeeded ? "" : input.SupervisorEmail.Trim();
        r.SupervisorPhone = input.NoApproverNeeded ? "" : input.SupervisorPhone.Trim();
        r.CardTypeCode = input.CardTypeCode;
        r.WeeklyLimitCash = input.WeeklyLimitCash;
        r.WeeklyLimitNonCash = input.WeeklyLimitNonCash;
        r.WeeklyLimitTotal = input.WeeklyLimitTotal;
        r.ECommerce = input.ECommerce;
        r.HeadApproverEmail = input.ECommerce ? input.HeadApproverEmail.Trim() : "";
        if (r.Type == RequestType.Change)
        {
            r.BlockCard = input.BlockCard;
            r.ResetBankingPassword = input.ResetBankingPassword;
            r.IssueNewAfterBlock = input.BlockCard && input.IssueNewAfterBlock;
            r.LimitChange = input.LimitChange;
            r.TemporaryFrom = input.LimitChange == LimitChangeKind.Temporary ? input.TemporaryFrom : null;
            r.TemporaryTo = input.LimitChange == LimitChangeKind.Temporary ? input.TemporaryTo : null;
        }
    }

    public static CardRequestInput ToInput(CardRequestDetail d) => new()
    {
        Type = d.Type,
        CompanyCode = d.CompanyCode,
        MainAccount = new AccountDto { AccountNumber = d.MainAccount.AccountNumber, Currency = d.MainAccount.Currency },
        AssignedAccounts = d.AssignedAccounts.Select(a => new AccountDto { AccountNumber = a.AccountNumber, Currency = a.Currency }).ToList(),
        FirstName = d.FirstName,
        LastName = d.LastName,
        Email = d.Email,
        Mobile = d.Mobile,
        JobPosition = d.JobPosition,
        SupervisorName = d.SupervisorName,
        SupervisorEmail = d.SupervisorEmail,
        SupervisorPhone = d.SupervisorPhone,
        NoApproverNeeded = d.NoApproverNeeded,
        CardTypeCode = d.CardTypeCode,
        WeeklyLimitCash = d.WeeklyLimitCash,
        WeeklyLimitNonCash = d.WeeklyLimitNonCash,
        WeeklyLimitTotal = d.WeeklyLimitTotal,
        ECommerce = d.ECommerce,
        HeadApproverEmail = d.HeadApproverEmail,
        TargetRequestId = d.TargetRequestId,
        BlockCard = d.BlockCard,
        ResetBankingPassword = d.ResetBankingPassword,
        IssueNewAfterBlock = d.IssueNewAfterBlock,
        LimitChange = d.LimitChange,
        TemporaryFrom = d.TemporaryFrom,
        TemporaryTo = d.TemporaryTo
    };


    /// <summary>The standing values of an issued card, in the shape of a request input (the "original" of a change).</summary>
    public static CardRequestInput ToInput(CardRequest r) => new()
    {
        Type = r.Type,
        CompanyCode = r.CompanyCode,
        MainAccount = ToDto(r.MainAccount),
        AssignedAccounts = r.AssignedAccounts.Select(ToDto).ToList(),
        FirstName = r.FirstName,
        LastName = r.LastName,
        Email = r.Email,
        Mobile = r.Mobile,
        JobPosition = r.JobPosition,
        SupervisorName = r.SupervisorName,
        SupervisorEmail = r.SupervisorEmail,
        SupervisorPhone = r.SupervisorPhone,
        NoApproverNeeded = r.NoApproverNeeded,
        CardTypeCode = r.CardTypeCode,
        WeeklyLimitCash = r.WeeklyLimitCash,
        WeeklyLimitNonCash = r.WeeklyLimitNonCash,
        WeeklyLimitTotal = r.WeeklyLimitTotal,
        ECommerce = r.ECommerce,
        HeadApproverEmail = r.HeadApproverEmail
    };

    private static AccountDto ToDto(AccountAssignment a) => new() { AccountNumber = a.AccountNumber, Currency = a.Currency };
    private static AccountAssignment ToEntity(AccountDto a) => new() { AccountNumber = a.AccountNumber.Trim(), Currency = a.Currency.Trim() };
}
