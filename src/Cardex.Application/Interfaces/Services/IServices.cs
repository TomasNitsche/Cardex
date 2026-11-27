using Cardex.Application.DTOs;

namespace Cardex.Application.Interfaces.Services;

public interface ICardRequestService
{
    Task<IReadOnlyList<CardRequestRow>> ListMineAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CardRequestRow>> ListAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CardRequestRow>> ListPendingApprovalsAsync(CancellationToken ct = default);
    /// <summary>What the current user approved, rejected or returned as an approver, newest first.</summary>
    Task<IReadOnlyList<ApprovalHistoryRow>> ListApprovalHistoryAsync(CancellationToken ct = default);
    Task<CardRequestDetail?> GetAsync(Guid id, CancellationToken ct = default);
    Task<ServiceResult> CreateAsync(CardRequestInput input, CancellationToken ct = default);
    Task<ServiceResult> UpdateAsync(Guid id, CardRequestInput input, CancellationToken ct = default);
    Task<ServiceResult> SubmitAsync(Guid id, CancellationToken ct = default);
    Task<ServiceResult> ApproveAsync(Guid id, DecisionInput input, CancellationToken ct = default);
    Task<ServiceResult> RejectAsync(Guid id, DecisionInput input, CancellationToken ct = default);
    Task<ServiceResult> ReturnForCompletionAsync(Guid id, DecisionInput input, CancellationToken ct = default);
    Task<ServiceResult> ProcessAsync(Guid id, ProcessingInput input, CancellationToken ct = default);
    Task<ServiceResult> AddDocumentAsync(Guid id, string fileName, string contentType, Stream content, CancellationToken ct = default);
    Task<(Stream Content, string FileName, string ContentType)?> OpenDocumentAsync(Guid documentId, CancellationToken ct = default);
    Task<ServiceResult> DeleteDocumentAsync(Guid documentId, CancellationToken ct = default);
}

public interface ILookupService
{
    Task<IReadOnlyList<CompanyDto>> GetCompaniesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<BankAccountDto>> GetAccountsAsync(string companyCode, bool cardAccountsOnly, CancellationToken ct = default);
    IReadOnlyList<CardTypeDto> GetCardTypes();
    Task<HolderProfileDto> GetMyProfileAsync(CancellationToken ct = default);
    Task<CurrentUserDto> GetMeAsync(CancellationToken ct = default);
}

/// <summary>Creates the application account of a person known to the company directory on first sight (Requester role).</summary>
public interface IUserProvisioningService
{
    /// <summary>The existing account, a newly created Requester account for a directory person, or null when the person is unknown.</summary>
    Task<Cardex.Domain.Entities.AppUser?> EnsureUserAsync(string userName, CancellationToken ct = default);
}

public interface IUserAdminService
{
    Task<IReadOnlyList<UserAdminDto>> ListAsync(CancellationToken ct = default);
    Task<ServiceResult> CreateAsync(UserAdminInput input, CancellationToken ct = default);
    Task<ServiceResult> UpdateAsync(Guid id, UserAdminInput input, CancellationToken ct = default);
    /// <summary>Removes the binding to the Microsoft account (administrator repair, e.g. after IT re-created the person in Entra); the next sign-in with Microsoft binds again.</summary>
    Task<ServiceResult> UnlinkMicrosoftAsync(Guid id, CancellationToken ct = default);
}

/// <summary>Sign-in by e-mail code for the people of the allowed company domains.</summary>
public interface ISignInService
{
    /// <summary>Sends a code when the address may sign in; the result never tells whether it does.</summary>
    Task<SignInCodeResponse> RequestCodeAsync(SignInCodeRequest request, CancellationToken ct = default);
    /// <summary>Checks the code and returns the person's account (created as Requester on first sign-in), or a failure.</summary>
    Task<SignInVerifyResponse> VerifyCodeAsync(SignInVerifyRequest request, CancellationToken ct = default);
    /// <summary>The address was verified by Microsoft (the web app checked the identity token): the same policy and account rules as for a code.</summary>
    Task<SignInVerifyResponse> SignInVerifiedAsync(SignInVerifiedRequest request, CancellationToken ct = default);
}

public interface IAllowedDomainService
{
    Task<IReadOnlyList<AllowedDomainDto>> ListAsync(CancellationToken ct = default);
    Task<ServiceResult> CreateAsync(AllowedDomainInput input, CancellationToken ct = default);
    Task<ServiceResult> UpdateAsync(Guid id, AllowedDomainInput input, CancellationToken ct = default);
}
