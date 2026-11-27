namespace Cardex.Application;

/// <summary>Audit actions written when an approver decides on a request — also what the approver history is built from.</summary>
public static class ApprovalActions
{
    public const string SupervisorApproved = "Approved by approver";
    /// <summary>What <see cref="SupervisorApproved"/> was written as before the supervisor became "the approver"; still read from history.</summary>
    public const string LegacySupervisorApproved = "Approved by supervisor";
    public const string HeadApproved = "Approved by head";
    public const string Rejected = "Rejected";
    public const string ReturnedForCompletion = "Returned for completion";

    public static readonly IReadOnlyList<string> All = [SupervisorApproved, LegacySupervisorApproved, HeadApproved, Rejected, ReturnedForCompletion];

    /// <summary>The approver step's approval, also as written before the rename.</summary>
    public static bool IsSupervisorApproval(string action) => action is SupervisorApproved or LegacySupervisorApproved;

    /// <summary>The decision as the approver reads it in the history.</summary>
    public static string DecisionLabel(string action) => action switch
    {
        SupervisorApproved or LegacySupervisorApproved or HeadApproved => "Approved",
        Rejected => "Rejected",
        ReturnedForCompletion => "Returned for completion",
        _ => action
    };
}
