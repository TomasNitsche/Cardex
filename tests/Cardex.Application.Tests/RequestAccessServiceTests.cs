using Cardex.Application.Interfaces.Security;
using Cardex.Application.Services;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;

namespace Cardex.Application.Tests;

public sealed class RequestAccessServiceTests
{
    private readonly RequestAccessService _sut = new();
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public void CanView_requester_sees_only_own_request()
    {
        var r = Request(RequestStatus.PendingSupervisor);
        Assert.True(_sut.CanView(User(OwnerId, "owner@cardex.test"), r));
        Assert.False(_sut.CanView(User(Guid.NewGuid(), "stranger@cardex.test"), r));
    }

    [Fact]
    public void An_assistant_owns_what_they_filed_only_while_they_have_the_function()
    {
        var assistantId = Guid.NewGuid();
        var r = Request(RequestStatus.PendingSupervisor);
        r.RequesterUserId = assistantId;   // filed for owner@cardex.test

        Assert.True(_sut.IsOwner(User(assistantId, "assistant@cardex.test", assistant: true), r));
        Assert.False(_sut.IsOwner(User(assistantId, "assistant@cardex.test"), r));
        Assert.True(_sut.IsOwner(User(OwnerId, "OWNER@cardex.test"), r));   // the holder, by the verified e-mail
    }

    [Fact]
    public void Only_an_assistant_may_request_for_somebody_else()
    {
        Assert.True(_sut.CanRequestFor(User(OwnerId, "owner@cardex.test"), "Owner@cardex.test"));
        Assert.False(_sut.CanRequestFor(User(OwnerId, "owner@cardex.test"), "other@cardex.test"));
        Assert.True(_sut.CanRequestFor(User(OwnerId, "owner@cardex.test", assistant: true), "other@cardex.test"));
    }

    [Fact]
    public void CanView_processor_sees_everything() =>
        Assert.True(_sut.CanView(User(Guid.NewGuid(), "p@cardex.test", UserRole.Processor), Request(RequestStatus.New)));

    [Fact]
    public void CanApprove_only_the_supervisor_at_the_supervisor_step()
    {
        var r = Request(RequestStatus.PendingSupervisor);
        Assert.True(_sut.CanApprove(User(Guid.NewGuid(), "SUPERVISOR@cardex.test"), r));
        Assert.False(_sut.CanApprove(User(Guid.NewGuid(), "head@cardex.test"), r));
    }

    [Fact]
    public void CanApprove_only_the_head_at_the_head_step()
    {
        var r = Request(RequestStatus.PendingHeadApproval);
        Assert.True(_sut.CanApprove(User(Guid.NewGuid(), "head@cardex.test"), r));
        Assert.False(_sut.CanApprove(User(Guid.NewGuid(), "supervisor@cardex.test"), r));
    }

    [Theory]
    [InlineData(RequestStatus.PendingSupervisor, true)]
    [InlineData(RequestStatus.Completed, false)]
    [InlineData(RequestStatus.Rejected, false)]
    public void CanEdit_owner_until_processed(RequestStatus status, bool expected) =>
        Assert.Equal(expected, _sut.CanEdit(User(OwnerId, "owner@cardex.test"), Request(status)));

    [Fact]
    public void CanEdit_is_denied_to_a_stranger() =>
        Assert.False(_sut.CanEdit(User(Guid.NewGuid(), "x@cardex.test"), Request(RequestStatus.New)));

    private static CardRequest Request(RequestStatus status) => new()
    {
        RequesterUserId = OwnerId, Email = "owner@cardex.test", Status = status, ECommerce = true,
        SupervisorEmail = "supervisor@cardex.test", HeadApproverEmail = "head@cardex.test"
    };

    private static CurrentUserContext User(Guid id, string email, UserRole role = UserRole.Requester, bool assistant = false) =>
        new(id, email, email, email, role, assistant);
}
