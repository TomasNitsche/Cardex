using Cardex.Application.DTOs;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;

namespace Cardex.Application;

/// <summary>Pure rules about request statuses. No I/O.</summary>
public static class RequestWorkflow
{
    /// <summary>
    /// The requester may edit until Card Office has sent the request to the bank (and never once completed or rejected): what the bank
    /// has received is no longer changed silently — a change of an issued card goes through a change request.
    /// </summary>
    public static bool IsEditableByRequester(RequestStatus status) =>
        status is not (RequestStatus.Completed or RequestStatus.Rejected or RequestStatus.SentToBank or RequestStatus.AwaitingSignature);

    public static bool IsPendingApproval(RequestStatus status) =>
        status is RequestStatus.PendingSupervisor or RequestStatus.PendingHeadApproval;

    /// <summary>
    /// Approved and with Card Office: waiting for their check and sending to the bank, sent to the bank, or the bank's documents waiting
    /// for signature.
    /// </summary>
    public static bool IsWithProcessor(RequestStatus status) =>
        status is RequestStatus.Approved or RequestStatus.SentToBank or RequestStatus.AwaitingSignature;

    /// <summary>The processor completes a request only after it went to the bank (sent by mail or recorded as sent by hand).</summary>
    public static bool CanBeCompleted(RequestStatus status) =>
        status is RequestStatus.SentToBank or RequestStatus.AwaitingSignature;

    /// <summary>
    /// Status a request gets when it is (re)sent to approval: the approver first; without an approver (declared by the requester)
    /// straight to the e-commerce approver, or approved when e-commerce is not requested. "Approved" never means "sent to the bank":
    /// Card Office checks the request (and the declaration) and sends it.
    /// </summary>
    public static RequestStatus StatusAfterSubmit(CardRequest r) =>
        r.NoApproverNeeded ? StatusAfterSupervisor(r) : RequestStatus.PendingSupervisor;

    /// <summary>Next status after the approver approved: head approval only for e-commerce.</summary>
    public static RequestStatus StatusAfterSupervisor(CardRequest r) =>
        r.ECommerce && !string.IsNullOrWhiteSpace(r.HeadApproverEmail)
            ? RequestStatus.PendingHeadApproval
            : RequestStatus.Approved;

    /// <summary>An edit of a request that is already in/after approval restarts the approval chain.</summary>
    public static bool EditRestartsApproval(RequestStatus current) =>
        current is not (RequestStatus.New or RequestStatus.ReturnedForCompletion);

    /// <summary>Status after an edit: a draft stays a draft, anything submitted goes through the approval again.</summary>
    public static RequestStatus StatusAfterEdit(CardRequest r) =>
        EditRestartsApproval(r.Status) ? StatusAfterSubmit(r) : r.Status;

    /// <summary>The lane of the register a request belongs to (see <see cref="RequestLane"/>).</summary>
    public static RequestLane LaneOf(CardRequest r)
    {
        if (r.IsBlocked) return RequestLane.Blocked;
        if (r.IsIssuedCard) return RequestLane.Issued;
        return r.Status switch
        {
            RequestStatus.Approved or RequestStatus.SentToBank or RequestStatus.AwaitingSignature => RequestLane.ToProcess,
            RequestStatus.Rejected or RequestStatus.Completed => RequestLane.Closed,
            _ => RequestLane.InApproval
        };
    }

    public static string Label(RequestStatus status) => status switch
    {
        RequestStatus.New => "New request",
        RequestStatus.ReturnedForCompletion => "Returned for completion",
        RequestStatus.PendingSupervisor => "Awaiting approver",
        RequestStatus.PendingHeadApproval => "Awaiting head approval",
        RequestStatus.Approved => "Approved",
        RequestStatus.SentToBank => "Sent to bank",
        RequestStatus.AwaitingSignature => "Waiting for signature",
        RequestStatus.Rejected => "Rejected",
        RequestStatus.Completed => "Completed",
        _ => status.ToString()
    };

    public static string Label(RequestType type) => type switch
    {
        RequestType.New => "New card",
        RequestType.Change => "Change",
        RequestType.NewAfterBlock => "New card after block",
        _ => type.ToString()
    };
}
