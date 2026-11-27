using Cardex.Application.DTOs;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;

namespace Cardex.Application;

/// <summary>
/// The road of a request as the requester sees it: which phases exist for this request, where it is now, who it waits for.
/// Pure: derived from the request and its audit history, nothing is stored.
/// </summary>
public static class RequestProgress
{
    // Audit actions written by CardRequestService that mark the phases.
    private const string Submitted = "Submitted for approval";
    private const string HeadApproved = ApprovalActions.HeadApproved;
    private const string SentToBank = "Sent to bank";
    private const string Completed = "Completed";
    private const string Edited = "Request edited";
    private const string RestartDetail = "Approval restarted";

    public static List<ProgressStepDto> Build(CardRequest r, IEnumerable<AuditEntry> history)
    {
        var entries = history.OrderBy(h => h.At).ToList();

        // An edit of a submitted request restarts the approval — earlier approvals no longer count.
        var cycleStart = entries.Where(h => h.Action == Submitted || (h.Action == Edited && h.Detail == RestartDetail))
            .Select(h => (DateTime?)h.At).LastOrDefault();
        var cycle = cycleStart is null ? entries : entries.Where(h => h.At >= cycleStart).ToList();
        AuditEntry? Last(string action) => cycle.LastOrDefault(h => h.Action == action);
        var approved = cycle.LastOrDefault(h => ApprovalActions.IsSupervisorApproval(h.Action));

        var needsHead = r.ECommerce && !string.IsNullOrWhiteSpace(r.HeadApproverEmail);
        // Without an approver (declared by the requester) the approver phase does not exist.
        var needsApprover = !r.NoApproverNeeded;
        var steps = new List<ProgressStepDto> { new("Submitted", null, cycleStart, StepState.Upcoming) };
        var supervisor = -1;
        if (needsApprover)
        {
            supervisor = steps.Count;
            steps.Add(new("Approver", approved?.UserName ?? r.SupervisorName, approved?.At, StepState.Upcoming));
        }
        var head = -1;
        if (needsHead)
        {
            head = steps.Count;
            steps.Add(new("E-commerce approval", Last(HeadApproved)?.UserName ?? r.HeadApproverEmail, Last(HeadApproved)?.At, StepState.Upcoming));
        }
        // Card Office checks the approved request and sends it to the bank (done once sent), then the bank issues the card / carries out the change.
        var check = steps.Count;
        steps.Add(new("Card Office check", Last(SentToBank)?.UserName, Last(SentToBank)?.At, StepState.Upcoming));
        var bank = steps.Count;
        steps.Add(new("Bank", null, null, StepState.Upcoming));
        steps.Add(new(r.Type == RequestType.Change ? "Change done" : "Card issued", null, Last(Completed)?.At, StepState.Upcoming));
        var done = steps.Count - 1;

        // Index of the phase the request is in now; -1 = everything is behind us.
        int current;
        var failed = -1;
        switch (r.Status)
        {
            case RequestStatus.New:
            case RequestStatus.ReturnedForCompletion: current = 0; break;
            case RequestStatus.PendingSupervisor: current = supervisor; break;
            case RequestStatus.PendingHeadApproval: current = head; break;
            case RequestStatus.Approved: current = check; break;   // Card Office checks it and sends it to the bank
            case RequestStatus.SentToBank:
            case RequestStatus.AwaitingSignature: current = bank; break;
            case RequestStatus.Completed: current = -1; break;
            case RequestStatus.Rejected:
                current = -1;
                // Rejected at the head step when the approver had already approved in this round (or there is none), otherwise at the approver.
                failed = needsHead && (approved is not null || !needsApprover) ? head : supervisor;
                break;
            default: current = 0; break;
        }

        for (var i = 0; i < steps.Count; i++)
        {
            var state = r.Status == RequestStatus.Completed ? StepState.Done
                : i == failed ? StepState.Failed
                : failed >= 0 && i > failed ? StepState.Upcoming
                : i < (failed >= 0 ? failed : current) ? StepState.Done
                : i == current ? StepState.Current
                : StepState.Upcoming;
            steps[i] = steps[i] with { State = state };
        }

        // The submission itself is a fact once the request left the requester.
        if (r.Status is not (RequestStatus.New or RequestStatus.ReturnedForCompletion))
            steps[0] = steps[0] with { State = StepState.Done };
        if (RequestWorkflow.IsWithProcessor(r.Status)) steps[done] = steps[done] with { State = StepState.Upcoming };
        return steps;
    }

    /// <summary>One plain sentence: where the request is and what happens next.</summary>
    public static string NextText(CardRequest r) => r.Status switch
    {
        RequestStatus.New => "Not submitted yet. Submit it for approval when you are ready.",
        RequestStatus.ReturnedForCompletion =>
            $"Returned for completion{(string.IsNullOrWhiteSpace(r.DecisionNote) ? "" : $": {r.DecisionNote}")}. Edit the request and submit it again.",
        RequestStatus.PendingSupervisor => $"Waiting for the approver ({r.SupervisorName}) to approve.",
        RequestStatus.PendingHeadApproval => r.NoApproverNeeded
            ? $"Submitted without an approver. Waiting for the e-commerce approval ({r.HeadApproverEmail})."
            : $"Approver approved. Waiting for the e-commerce approval ({r.HeadApproverEmail}).",
        RequestStatus.AwaitingSignature =>
            "The bank's documents have arrived and wait for the card holder's signature. Card Office will arrange the signing.",
        RequestStatus.Approved => r.NoApproverNeeded && !r.ECommerce
            ? "Submitted without an approver. Card Office checks the request and sends it to the bank."
            : "Approved. Card Office checks the request and sends it to the bank.",
        RequestStatus.SentToBank => r.Type == RequestType.Change
            ? "Sent to the bank. Card Office will confirm here once the change is carried out."
            : "Sent to the bank. The bank prepares documents for signing; once the card is issued, Card Office hands it over to you and records it here.",
        RequestStatus.Rejected => $"Rejected{(string.IsNullOrWhiteSpace(r.DecisionNote) ? "." : $": {r.DecisionNote}")}",
        RequestStatus.Completed => r.Type == RequestType.Change
            ? "Done — the change was carried out."
            : r.CardLast4 is null ? "Done — the card is issued and handed over."
              : $"Done — the card ending {r.CardLast4} was issued{(r.HandoverDate is { } d ? $" and handed over on {d:d MMM yyyy}" : "")}.",
        _ => ""
    };
}
