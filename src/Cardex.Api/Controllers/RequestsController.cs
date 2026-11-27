using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cardex.Api.Controllers;

[ApiController]
[Route("api/requests")]
public class RequestsController(ICardRequestService service) : ControllerBase
{
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<CardRequestRow>>> Mine(CancellationToken ct) =>
        Ok(await service.ListMineAsync(ct));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CardRequestRow>>> All(CancellationToken ct) =>
        Ok(await service.ListAllAsync(ct));

    [HttpGet("approvals")]
    public async Task<ActionResult<IReadOnlyList<CardRequestRow>>> Approvals(CancellationToken ct) =>
        Ok(await service.ListPendingApprovalsAsync(ct));

    [HttpGet("approvals/history")]
    public async Task<ActionResult<IReadOnlyList<ApprovalHistoryRow>>> ApprovalHistory(CancellationToken ct) =>
        Ok(await service.ListApprovalHistoryAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CardRequestDetail>> Get(Guid id, CancellationToken ct)
    {
        var detail = await service.GetAsync(id, ct);
        return detail is null ? NotFound() : Ok(detail);
    }

    // Business-rule failures are a normal outcome the UI shows to the user: returned as 200 with Errors.
    [HttpPost]
    public async Task<ActionResult<ServiceResult>> Create(CardRequestInput input, CancellationToken ct) =>
        Ok(await service.CreateAsync(input, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ServiceResult>> Update(Guid id, CardRequestInput input, CancellationToken ct) =>
        Ok(await service.UpdateAsync(id, input, ct));

    [HttpPost("{id:guid}/submit")]
    public async Task<ActionResult<ServiceResult>> Submit(Guid id, CancellationToken ct) =>
        Ok(await service.SubmitAsync(id, ct));

    [HttpPost("{id:guid}/approve")]
    public async Task<ActionResult<ServiceResult>> Approve(Guid id, DecisionInput input, CancellationToken ct) =>
        Ok(await service.ApproveAsync(id, input, ct));

    [HttpPost("{id:guid}/reject")]
    public async Task<ActionResult<ServiceResult>> Reject(Guid id, DecisionInput input, CancellationToken ct) =>
        Ok(await service.RejectAsync(id, input, ct));

    [HttpPost("{id:guid}/return")]
    public async Task<ActionResult<ServiceResult>> Return(Guid id, DecisionInput input, CancellationToken ct) =>
        Ok(await service.ReturnForCompletionAsync(id, input, ct));

    [HttpPut("{id:guid}/processing")]
    public async Task<ActionResult<ServiceResult>> Process(Guid id, ProcessingInput input, CancellationToken ct) =>
        Ok(await service.ProcessAsync(id, input, ct));

    [HttpPost("{id:guid}/documents")]
    public async Task<ActionResult<ServiceResult>> AddDocument(Guid id, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return Ok(await service.AddDocumentAsync(id, file.FileName, file.ContentType, stream, ct));
    }

    [HttpGet("documents/{documentId:guid}")]
    public async Task<IActionResult> Download(Guid documentId, CancellationToken ct)
    {
        var doc = await service.OpenDocumentAsync(documentId, ct);
        return doc is null ? NotFound() : File(doc.Value.Content, doc.Value.ContentType, doc.Value.FileName);
    }

    [HttpDelete("documents/{documentId:guid}")]
    public async Task<ActionResult<ServiceResult>> DeleteDocument(Guid documentId, CancellationToken ct) =>
        Ok(await service.DeleteDocumentAsync(documentId, ct));
}
