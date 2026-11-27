using Cardex.Application.Interfaces.Security;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;

namespace Cardex.Application.Services;

/// <summary>Single place deciding who may see/edit/approve/process a request.</summary>
public sealed class RequestAccessService
{
    public bool CanView(CurrentUserContext user, CardRequest r) =>
        RolePermissions.CanSeeAllRequests(user.Role)
        || IsOwner(user, r)
        || IsNamedApprover(user, r);

    public bool CanEdit(CurrentUserContext user, CardRequest r) =>
        RequestWorkflow.IsEditableByRequester(r.Status)
        && (IsOwner(user, r) || RolePermissions.CanProcess(user.Role));

    /// <summary>
    /// The request is the person's own: it names them as the card holder (matched by the e-mail they signed in with, which the
    /// sign-in has verified — also when an assistant filed it for them), or they filed it while they have the assistant function.
    /// Without the function (removed by an administrator) an assistant is a plain requester again and keeps only their own cards.
    /// </summary>
    public bool IsOwner(CurrentUserContext user, CardRequest r) =>
        Same(user.Email, r.Email) || (r.RequesterUserId == user.UserId && user.IsAssistant);

    /// <summary>
    /// Whether the person may file a request for this card holder: themselves always; somebody else only with the assistant
    /// function (or as a processor / administrator).
    /// </summary>
    public bool CanRequestFor(CurrentUserContext user, string holderEmail) =>
        Same(user.Email, holderEmail) || user.IsAssistant || RolePermissions.CanProcess(user.Role);

    /// <summary>Approver rights come from being named on the request at the step it currently waits for.</summary>
    public bool CanApprove(CurrentUserContext user, CardRequest r) => r.Status switch
    {
        RequestStatus.PendingSupervisor => !r.NoApproverNeeded && Same(user.Email, r.SupervisorEmail),
        RequestStatus.PendingHeadApproval => Same(user.Email, r.HeadApproverEmail),
        _ => false
    };

    public bool CanProcess(CurrentUserContext user, CardRequest r) =>
        RolePermissions.CanProcess(user.Role) && r.Status != RequestStatus.Rejected;

    private static bool IsNamedApprover(CurrentUserContext user, CardRequest r) =>
        (!r.NoApproverNeeded && Same(user.Email, r.SupervisorEmail)) || (r.ECommerce && Same(user.Email, r.HeadApproverEmail));

    private static bool Same(string a, string b) =>
        !string.IsNullOrWhiteSpace(a) && string.Equals(a.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
}
