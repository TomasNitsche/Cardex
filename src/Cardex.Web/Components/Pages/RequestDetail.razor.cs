using Cardex.Application;
using Cardex.Application.DTOs;
using Cardex.Domain.Enums;
using Cardex.Web.Components.Shared;
using Cardex.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using Radzen;

namespace Cardex.Web.Components.Pages;

public partial class RequestDetail
{
    [Inject] private CardexApiClient Api { get; set; } = null!;
    [Inject] private IJSRuntime Js { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }

    private CardRequestDetail? _d;
    private ProcessingInput _p = new();
    private string _decisionNote = "";
    private string? _message;
    private bool _isError;
    private bool _loading = true;
    private bool _busy;

    private IReadOnlyList<Crumb> Crumbs => [new("Cardex", "/"), new($"Request #{_d?.Number}")];

    protected override async Task OnParametersSetAsync() => await LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            _d = await Api.GetRequestAsync(Id);
            if (_d is not null)
                _p = new ProcessingInput
                {
                    CardLast4 = _d.CardLast4,
                    CardValidTo = _d.CardValidTo,
                    HandoverDate = _d.HandoverDate,
                    SalaryDeductionAgreementSigned = _d.SalaryDeductionAgreementSigned,
                    SignedByHolder = _d.SignedByHolder,
                    ProcessorNote = _d.ProcessorNote
                };
        }
        finally
        {
            _loading = false;
        }
    }

    private Task Approve() => Run(() => Api.ApproveAsync(Id, string.IsNullOrWhiteSpace(_decisionNote) ? null : _decisionNote), "Request approved.");
    private Task Reject() => Run(() => Api.RejectAsync(Id, _decisionNote), "Request rejected.");
    private Task Return() => Run(() => Api.ReturnAsync(Id, _decisionNote), "Request returned for completion.");

    private Task SaveProcessing(bool complete)
    {
        _p.Complete = complete;
        _p.MarkAwaitingSignature = false;
        _p.SendToBank = false;
        _p.MarkSentByHand = false;
        return Run(() => Api.ProcessAsync(Id, _p), complete ? "Request completed." : "Saved.");
    }

    /// <summary>The processor checked the approved request: it goes to the bank only now (never automatically).</summary>
    private async Task SendToBank()
    {
        await Run(() => Api.ProcessAsync(Id, new ProcessingInput { SendToBank = true }), "Sent to the bank.");
        // A failed mail is written to the history: reload so that it shows.
        if (_isError) await LoadAsync();
    }

    /// <summary>
    /// The processor sent the request to the bank outside the application (the mail failed, the mail service cannot carry the
    /// attachments yet, or it was sent before this step existed): record it as sent without mailing the bank again.
    /// </summary>
    private Task MarkSentByHand() =>
        Run(() => Api.ProcessAsync(Id, new ProcessingInput { MarkSentByHand = true }), "Recorded as sent to the bank.");

    /// <summary>The bank's paper documents arrived: the request now waits for the holder's signature (recorded by hand).</summary>
    private Task MarkAwaitingSignature() =>
        Run(() => Api.ProcessAsync(Id, new ProcessingInput { MarkAwaitingSignature = true }), "Marked as waiting for signature.");

    private string ProcessingSubtitle => _d!.Status switch
    {
        RequestStatus.Approved =>
            "Approved — check the request (and, without an approver, the requester's declaration), then send it to the bank. Nothing has been sent to the bank yet.",
        RequestStatus.SentToBank when _d.Type == RequestType.Change =>
            "Sent to the bank — mark it as completed once the bank has carried out the change; the card register is updated automatically.",
        RequestStatus.SentToBank =>
            "Sent to the bank — when the bank's documents arrive for signing, mark the request as waiting for signature; enter the card data and mark it as completed once the card is handed over.",
        RequestStatus.AwaitingSignature =>
            "Waiting for the card holder's signature on the bank's documents — enter the card data and mark it as completed once the card is handed over.",
        _ => "Add or correct card data and documents."
    };

    private Task DeleteDoc(DocumentDto doc) => Run(() => Api.DeleteDocumentAsync(doc.Id), "Document deleted.");

    private async Task Upload(InputFileChangeEventArgs e)
    {
        await Run(async () =>
        {
            var result = ServiceResult.Ok();
            foreach (var file in e.GetMultipleFiles(10))
            {
                await using var stream = file.OpenReadStream(20 * 1024 * 1024);
                var r = await Api.UploadDocumentAsync(Id, file.Name, file.ContentType, stream);
                if (!r.Success) result.Errors.AddRange(r.Errors.Select(x => $"{file.Name}: {x}"));
            }
            return result;
        }, "Documents uploaded.");
    }

    private async Task Download(DocumentDto doc)
    {
        _busy = true;
        try
        {
            var (content, contentType, fileName) = await Api.DownloadDocumentAsync(doc.Id);
            await Js.InvokeVoidAsync("cardexDownloadFile", fileName, contentType, Convert.ToBase64String(content));
        }
        catch (Exception ex)
        {
            _message = $"Download failed: {ex.Message}";
            _isError = true;
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task Run(Func<Task<ServiceResult>> action, string successMessage)
    {
        _busy = true;
        _message = null;
        try
        {
            var result = await action();
            _isError = !result.Success;
            _message = result.Success ? successMessage : string.Join(" ", result.Errors);
            if (result.Success) { _decisionNote = ""; await LoadAsync(); }
        }
        catch (Exception ex)
        {
            _isError = true;
            _message = ex.Message;
        }
        finally
        {
            _busy = false;
        }
    }
}
