using Cardex.Application.DTOs;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;

namespace Cardex.Application.Tests;

public sealed class RequestProgressTests
{
    private static readonly DateTime T0 = new(2026, 10, 7, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Without_ecommerce_there_is_no_head_phase()
    {
        var steps = RequestProgress.Build(Request(RequestStatus.PendingSupervisor), []);

        Assert.Equal(["Submitted", "Approver", "Card Office check", "Bank", "Card issued"], steps.Select(s => s.Label));
    }

    [Fact]
    public void With_ecommerce_the_head_approval_is_a_phase_between_approver_and_bank()
    {
        var steps = RequestProgress.Build(Request(RequestStatus.PendingSupervisor, ecommerce: true), []);

        Assert.Equal(["Submitted", "Approver", "E-commerce approval", "Card Office check", "Bank", "Card issued"], steps.Select(s => s.Label));
    }

    [Theory]
    [InlineData(RequestStatus.New, 0)]
    [InlineData(RequestStatus.PendingSupervisor, 1)]
    [InlineData(RequestStatus.Approved, 2)]
    [InlineData(RequestStatus.SentToBank, 3)]
    [InlineData(RequestStatus.AwaitingSignature, 3)]
    public void Current_phase_follows_the_status(RequestStatus status, int currentIndex)
    {
        var steps = RequestProgress.Build(Request(status), []);

        for (var i = 0; i < steps.Count; i++)
        {
            var expected = i < currentIndex ? StepState.Done : i == currentIndex ? StepState.Current : StepState.Upcoming;
            if (status == RequestStatus.New && i == 0) expected = StepState.Current;
            Assert.Equal(expected, steps[i].State);
        }
    }

    [Fact]
    public void Head_phase_is_current_after_the_supervisor_approved()
    {
        var steps = RequestProgress.Build(Request(RequestStatus.PendingHeadApproval, ecommerce: true), []);

        Assert.Equal([StepState.Done, StepState.Done, StepState.Current, StepState.Upcoming, StepState.Upcoming, StepState.Upcoming], steps.Select(s => s.State));
    }

    [Fact]
    public void A_completed_request_has_every_phase_done()
    {
        var steps = RequestProgress.Build(Request(RequestStatus.Completed, ecommerce: true), []);

        Assert.All(steps, s => Assert.Equal(StepState.Done, s.State));
    }

    [Fact]
    public void A_returned_request_is_back_at_the_requester()
    {
        var steps = RequestProgress.Build(Request(RequestStatus.ReturnedForCompletion), []);

        Assert.Equal(StepState.Current, steps[0].State);
        Assert.Equal(StepState.Upcoming, steps[1].State);
    }

    [Fact]
    public void Rejection_marks_the_supervisor_phase_failed_when_nobody_approved_yet()
    {
        var steps = RequestProgress.Build(Request(RequestStatus.Rejected, ecommerce: true), []);

        Assert.Equal([StepState.Done, StepState.Failed, StepState.Upcoming, StepState.Upcoming, StepState.Upcoming, StepState.Upcoming], steps.Select(s => s.State));
    }

    [Fact]
    public void Rejection_marks_the_head_phase_failed_when_the_supervisor_had_approved()
    {
        var history = new[] { Entry("Submitted for approval", 0), Entry("Approved by supervisor", 1, "Pavel Miler") };

        var steps = RequestProgress.Build(Request(RequestStatus.Rejected, ecommerce: true), history);

        Assert.Equal([StepState.Done, StepState.Done, StepState.Failed, StepState.Upcoming, StepState.Upcoming, StepState.Upcoming], steps.Select(s => s.State));
    }

    [Fact]
    public void Phases_show_who_decided_and_when()
    {
        var history = new[] { Entry("Submitted for approval", 0), Entry("Approved by supervisor", 3, "Pavel Miler"), Entry("Sent to bank", 3) };

        var steps = RequestProgress.Build(Request(RequestStatus.SentToBank), history);

        Assert.Equal(T0, steps[0].At);
        Assert.Equal("Pavel Miler", steps[1].Who);
        Assert.Equal(T0.AddHours(3), steps[1].At);
        Assert.Equal(T0.AddHours(3), steps[2].At);
    }

    [Fact]
    public void An_edit_that_restarted_the_approval_hides_the_earlier_approval()
    {
        var history = new[]
        {
            Entry("Submitted for approval", 0), Entry("Approved by supervisor", 1, "Pavel Miler"),
            Entry("Request edited", 5, detail: "Approval restarted")
        };

        var steps = RequestProgress.Build(Request(RequestStatus.PendingSupervisor), history);

        Assert.Null(steps[1].At);                       // the old approval no longer counts
        Assert.Equal(T0.AddHours(5), steps[0].At);      // "submitted" is the restart
        Assert.Equal(StepState.Current, steps[1].State);
    }

    [Fact]
    public void A_change_ends_with_change_done()
    {
        var change = Request(RequestStatus.PendingSupervisor);
        change.Type = RequestType.Change;

        Assert.Equal("Change done", RequestProgress.Build(change, []).Last().Label);
    }

    [Theory]
    [InlineData(RequestStatus.PendingSupervisor, "Pavel Miler")]
    [InlineData(RequestStatus.Approved, "Card Office checks the request and sends it to the bank")]
    [InlineData(RequestStatus.SentToBank, "Sent to the bank")]
    [InlineData(RequestStatus.New, "Not submitted")]
    public void Next_text_says_who_it_waits_for_or_what_happens(RequestStatus status, string expectedPart) =>
        Assert.Contains(expectedPart, RequestProgress.NextText(Request(status)));

    [Fact]
    public void Next_text_of_a_completed_card_names_its_last_digits_only()
    {
        var card = Request(RequestStatus.Completed);
        card.CardLast4 = "4821";
        card.HandoverDate = new DateOnly(2026, 10, 9);

        var text = RequestProgress.NextText(card);

        Assert.Contains("4821", text);
        Assert.Contains("9 Oct 2026", text);
    }

    [Fact]
    public void Next_text_of_a_rejection_includes_the_reason()
    {
        var rejected = Request(RequestStatus.Rejected);
        rejected.DecisionNote = "Not needed";

        Assert.Equal("Rejected: Not needed", RequestProgress.NextText(rejected));
    }

    private static CardRequest Request(RequestStatus status, bool ecommerce = false) => new()
    {
        Status = status,
        ECommerce = ecommerce,
        HeadApproverEmail = ecommerce ? "head@cardex.test" : "",
        SupervisorName = "Pavel Miler",
        SupervisorEmail = "pavel@cardex.test"
    };

    private static AuditEntry Entry(string action, int hours, string user = "Someone", string? detail = null) =>
        new() { Id = Guid.NewGuid(), At = T0.AddHours(hours), UserName = user, Action = action, Detail = detail };
}
