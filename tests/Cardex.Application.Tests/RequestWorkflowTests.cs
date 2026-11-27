using Cardex.Application.DTOs;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;

namespace Cardex.Application.Tests;

public sealed class RequestWorkflowTests
{
    [Theory]
    [InlineData(RequestStatus.New, true)]
    [InlineData(RequestStatus.ReturnedForCompletion, true)]
    [InlineData(RequestStatus.PendingSupervisor, true)]
    [InlineData(RequestStatus.PendingHeadApproval, true)]
    [InlineData(RequestStatus.Approved, true)]
    [InlineData(RequestStatus.SentToBank, false)]
    [InlineData(RequestStatus.AwaitingSignature, false)]
    [InlineData(RequestStatus.Rejected, false)]
    [InlineData(RequestStatus.Completed, false)]
    public void IsEditableByRequester_follows_status(RequestStatus status, bool expected) =>
        Assert.Equal(expected, RequestWorkflow.IsEditableByRequester(status));

    [Theory]
    [InlineData(RequestStatus.New, RequestStatus.New)]
    [InlineData(RequestStatus.ReturnedForCompletion, RequestStatus.ReturnedForCompletion)]
    [InlineData(RequestStatus.PendingHeadApproval, RequestStatus.PendingSupervisor)]
    [InlineData(RequestStatus.Approved, RequestStatus.PendingSupervisor)]
    public void StatusAfterEdit_restarts_approval_once_submitted(RequestStatus from, RequestStatus expected) =>
        Assert.Equal(expected, RequestWorkflow.StatusAfterEdit(new CardRequest { Status = from }));

    [Fact]
    public void Without_an_approver_a_submission_skips_the_approver_step()
    {
        Assert.Equal(RequestStatus.Approved, RequestWorkflow.StatusAfterSubmit(new CardRequest { NoApproverNeeded = true }));
        Assert.Equal(RequestStatus.PendingHeadApproval,
            RequestWorkflow.StatusAfterSubmit(new CardRequest { NoApproverNeeded = true, ECommerce = true, HeadApproverEmail = "head@cardex.test" }));
        Assert.Equal(RequestStatus.PendingSupervisor, RequestWorkflow.StatusAfterSubmit(new CardRequest()));
    }

    [Fact]
    public void An_edit_of_an_approved_request_without_an_approver_is_approved_again() =>
        Assert.Equal(RequestStatus.Approved,
            RequestWorkflow.StatusAfterEdit(new CardRequest { Status = RequestStatus.Approved, NoApproverNeeded = true }));

    [Fact]
    public void StatusAfterSupervisor_goes_to_head_only_for_ecommerce()
    {
        Assert.Equal(RequestStatus.Approved, RequestWorkflow.StatusAfterSupervisor(new CardRequest()));
        Assert.Equal(RequestStatus.PendingHeadApproval,
            RequestWorkflow.StatusAfterSupervisor(new CardRequest { ECommerce = true, HeadApproverEmail = "head@cardex.test" }));
    }
}

public sealed class RequestLaneTests
{
    [Theory]
    [InlineData(RequestType.New, RequestStatus.New, false, RequestLane.InApproval)]
    [InlineData(RequestType.New, RequestStatus.ReturnedForCompletion, false, RequestLane.InApproval)]
    [InlineData(RequestType.New, RequestStatus.PendingSupervisor, false, RequestLane.InApproval)]
    [InlineData(RequestType.New, RequestStatus.PendingHeadApproval, false, RequestLane.InApproval)]
    [InlineData(RequestType.New, RequestStatus.Approved, false, RequestLane.ToProcess)]
    [InlineData(RequestType.Change, RequestStatus.Approved, false, RequestLane.ToProcess)]
    [InlineData(RequestType.New, RequestStatus.AwaitingSignature, false, RequestLane.ToProcess)]
    [InlineData(RequestType.New, RequestStatus.SentToBank, false, RequestLane.ToProcess)]
    [InlineData(RequestType.New, RequestStatus.Completed, false, RequestLane.Issued)]
    [InlineData(RequestType.NewAfterBlock, RequestStatus.Completed, false, RequestLane.Issued)]
    [InlineData(RequestType.New, RequestStatus.Completed, true, RequestLane.Blocked)]
    [InlineData(RequestType.Change, RequestStatus.Completed, false, RequestLane.Closed)]
    [InlineData(RequestType.New, RequestStatus.Rejected, false, RequestLane.Closed)]
    public void LaneOf_groups_requests_by_whose_turn_it_is(RequestType type, RequestStatus status, bool blocked, RequestLane expected) =>
        Assert.Equal(expected, RequestWorkflow.LaneOf(new CardRequest { Type = type, Status = status, IsBlocked = blocked }));
}
