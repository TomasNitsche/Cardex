namespace Cardex.Domain.Enums;

public enum RequestStatus
{
    /// <summary>Saved by the requester, not yet sent to approval.</summary>
    New = 1,
    ReturnedForCompletion = 2,
    PendingSupervisor = 3,
    PendingHeadApproval = 4,
    Approved = 5,
    Rejected = 6,
    /// <summary>Card issued and handed over (or change carried out). Final.</summary>
    Completed = 7,
    /// <summary>The bank's paper documents have arrived and wait for the holder's signature. Set by the processor by hand.</summary>
    AwaitingSignature = 8,
    /// <summary>Approved, checked by the processor and sent to the bank by them (never automatically).</summary>
    SentToBank = 9
}
