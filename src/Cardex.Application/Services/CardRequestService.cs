using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Integrations;
using Cardex.Application.Interfaces.Repositories;
using Cardex.Application.Interfaces.Security;
using Cardex.Application.Interfaces.Services;
using Cardex.Application.Mappings;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;
using System.Net;
using Microsoft.Extensions.Options;

namespace Cardex.Application.Services;

public sealed class CardRequestService(
    ICardRequestRepository requests,
    IDocumentRepository documents,
    IAuditRepository audit,
    IFileStorage storage,
    IClubRegistryClient clubRegistry,
    IMailSender mail,
    ICurrentUserAccessor currentUser,
    RequestAccessService access,
    IOptions<MailRoutingOptions> mailRouting,
    SignInPolicy signInPolicy,
    IUserRepository users) : ICardRequestService
{
    private const long MaxDocumentBytes = 20 * 1024 * 1024;

    public async Task<IReadOnlyList<CardRequestRow>> ListMineAsync(CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        // Own = filed by the person or naming them as the card holder (an assistant filed it for them).
        // What a former assistant filed for others is no longer theirs (RequestAccessService.IsOwner).
        var list = (await requests.ListByRequesterAsync(user.UserId, user.Email, ct)).Where(r => access.IsOwner(user, r)).ToList();
        return BuildRows(list, user);
    }

    public async Task<IReadOnlyList<CardRequestRow>> ListAllAsync(CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        if (!RolePermissions.CanSeeAllRequests(user.Role))
            throw new UnauthorizedAccessException("Processor access is required.");
        var list = await requests.ListAllAsync(ct);
        return BuildRows(list, user);
    }

    public async Task<IReadOnlyList<CardRequestRow>> ListPendingApprovalsAsync(CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var list = await requests.ListPendingForApproverAsync(user.Email, ct);
        return list.Where(r => access.CanApprove(user, r))
            .OrderBy(r => r.UpdatedAt).Select(r => CardRequestMapper.ToRow(r, false)).ToList();
    }

    public async Task<IReadOnlyList<ApprovalHistoryRow>> ListApprovalHistoryAsync(CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var rows = new List<ApprovalHistoryRow>();
        foreach (var d in await audit.ListDecisionsByUserAsync(user.UserId, ct))
        {
            var r = await requests.GetByIdAsync(d.RequestId!.Value, ct);
            if (r is null) continue;
            rows.Add(new ApprovalHistoryRow
            {
                RequestId = r.Id,
                Number = r.Number,
                DecidedAt = d.At,
                Decision = ApprovalActions.DecisionLabel(d.Action),
                Note = d.Detail,
                HolderName = r.HolderFullName,
                CompanyName = r.CompanyName,
                CardTypeName = CardTypeCatalog.Find(r.CardTypeCode)?.Name ?? r.CardTypeCode,
                WeeklyLimitTotal = r.WeeklyLimitTotal,
                CurrentStatus = r.Status,
                CurrentStatusLabel = RequestWorkflow.Label(r.Status),
                CanOpen = access.CanView(user, r)
            });
        }
        return rows;
    }

    public async Task<CardRequestDetail?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var r = await requests.GetByIdAsync(id, ct);
        // A foreign request looks exactly like a missing one.
        if (r is null || !access.CanView(user, r)) return null;

        var docs = await documents.ListByRequestAsync(id, ct);
        var history = await audit.ListByRequestAsync(id, ct);
        CardRequest? target = r.TargetRequestId is { } targetId ? await requests.GetByIdAsync(targetId, ct) : null;
        var lines = r.Type == RequestType.Change && target is not null
            ? RequestChanges.Diff(CardRequestMapper.ToInput(target), CardRequestMapper.ToInput(r))
            : [];
        var detail = CardRequestMapper.ToDetail(r, access.CanEdit(user, r), access.CanApprove(user, r), access.CanProcess(user, r), docs, history, target?.Number, lines);
        detail.Progress = RequestProgress.Build(r, history);
        // Filed for somebody else (by an assistant): say who filed it.
        var filer = await users.GetByIdAsync(r.RequesterUserId, ct);
        if (filer is not null && !Same(filer.Email, r.Email)) detail.FiledByName = filer.DisplayName;
        return detail;
    }

    public async Task<ServiceResult> CreateAsync(CardRequestInput input, CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var now = DateTime.UtcNow;
        var r = new CardRequest
        {
            Type = input.Type,
            Status = RequestStatus.New,
            CreatedAt = now,
            UpdatedAt = now,
            RequesterUserId = user.UserId
        };
        if (input.Type != RequestType.New)
        {
            var targetError = await BindTargetAsync(user, input, r, ct);
            if (targetError is not null) return ServiceResult.Fail(targetError);
        }

        CardRequestMapper.Apply(input, r);
        r.CompanyName = await ResolveCompanyNameAsync(r.CompanyCode, ct);
        NormalizeChange(r);

        var errors = await ValidateAsync(user, r, ct);
        if (errors.Count > 0) return ServiceResult.Fail(errors);

        await requests.SaveAsync(r, ct);
        await Audit(user, r.Id, "Request created", $"#{r.Number} · {RequestWorkflow.Label(r.Type)}", ct);

        if (input.Submit) return await SubmitInternalAsync(user, r, ct);
        return ServiceResult.Ok(r.Id);
    }

    public async Task<ServiceResult> UpdateAsync(Guid id, CardRequestInput input, CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var r = await requests.GetByIdAsync(id, ct);
        if (r is null || !access.CanView(user, r)) return ServiceResult.Fail("Request not found.");
        if (!access.CanEdit(user, r)) return ServiceResult.Fail("This request can no longer be edited.");

        if (r.Type == RequestType.Change)
        {
            // Company and card type are those of the card and cannot be edited.
            input.CompanyCode = r.CompanyCode;
            input.CardTypeCode = r.CardTypeCode;
        }
        CardRequestMapper.Apply(input, r);
        r.CompanyName = await ResolveCompanyNameAsync(r.CompanyCode, ct);
        NormalizeChange(r);
        var errors = await ValidateAsync(user, r, ct);
        if (errors.Count > 0) return ServiceResult.Fail(errors);

        var restarted = RequestWorkflow.EditRestartsApproval(r.Status);
        r.Status = RequestWorkflow.StatusAfterEdit(r);
        r.DecisionNote = null;
        r.UpdatedAt = DateTime.UtcNow;
        await requests.SaveAsync(r, ct);

        await Audit(user, r.Id, "Request edited", restarted ? "Approval restarted" : null, ct);
        if (restarted) await AfterSubmitAsync(r, ct);

        if (input.Submit && r.Status is RequestStatus.New or RequestStatus.ReturnedForCompletion)
            return await SubmitInternalAsync(user, r, ct);
        return ServiceResult.Ok(r.Id);
    }

    public async Task<ServiceResult> SubmitAsync(Guid id, CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var r = await requests.GetByIdAsync(id, ct);
        if (r is null || !access.CanView(user, r)) return ServiceResult.Fail("Request not found.");
        if (!access.IsOwner(user, r) && !RolePermissions.CanProcess(user.Role))
            return ServiceResult.Fail("Only the requester can submit this request.");
        if (r.Status is not (RequestStatus.New or RequestStatus.ReturnedForCompletion))
            return ServiceResult.Fail("This request has already been submitted.");
        return await SubmitInternalAsync(user, r, ct);
    }

    public async Task<ServiceResult> ApproveAsync(Guid id, DecisionInput input, CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var r = await requests.GetByIdAsync(id, ct);
        if (r is null || !access.CanApprove(user, r)) return ServiceResult.Fail("You cannot approve this request.");

        var step = r.Status;
        r.Status = step == RequestStatus.PendingSupervisor ? RequestWorkflow.StatusAfterSupervisor(r) : RequestStatus.Approved;
        r.DecisionNote = null;
        r.UpdatedAt = DateTime.UtcNow;
        await requests.SaveAsync(r, ct);
        await Audit(user, r.Id, step == RequestStatus.PendingSupervisor ? ApprovalActions.SupervisorApproved : ApprovalActions.HeadApproved, input.Note, ct);

        // After the last approval the request waits for Card Office, who checks it and sends it to the bank — never automatically.
        if (r.Status == RequestStatus.PendingHeadApproval) await NotifyApproverAsync(r, ct);
        return ServiceResult.Ok(r.Id);
    }

    public Task<ServiceResult> RejectAsync(Guid id, DecisionInput input, CancellationToken ct = default) =>
        DecideAsync(id, input, RequestStatus.Rejected, ApprovalActions.Rejected, ct);

    public Task<ServiceResult> ReturnForCompletionAsync(Guid id, DecisionInput input, CancellationToken ct = default) =>
        DecideAsync(id, input, RequestStatus.ReturnedForCompletion, ApprovalActions.ReturnedForCompletion, ct);

    public async Task<ServiceResult> ProcessAsync(Guid id, ProcessingInput input, CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var r = await requests.GetByIdAsync(id, ct);
        if (r is null || !access.CanProcess(user, r)) return ServiceResult.Fail("You cannot process this request.");

        if (input.SendToBank && !input.Complete) return await SendToBankByProcessorAsync(user, r, byHand: false, ct);
        if (input.MarkSentByHand && !input.Complete) return await SendToBankByProcessorAsync(user, r, byHand: true, ct);
        if (input.MarkAwaitingSignature && !input.Complete) return await MarkAwaitingSignatureAsync(user, r, ct);
        if (r.Type == RequestType.Change) return await ProcessChangeAsync(user, r, input, ct);

        var digits = new string((input.CardLast4 ?? "").Where(char.IsDigit).ToArray());
        if (!string.IsNullOrEmpty(digits) && digits.Length != 4)
            return ServiceResult.Fail("Enter exactly the last 4 digits of the card number.");

        if (input.Complete)
        {
            if (!RequestWorkflow.CanBeCompleted(r.Status) && r.Status != RequestStatus.Completed)
                return ServiceResult.Fail("Only a request that was sent to the bank can be completed.");
            if (digits.Length != 4 || input.HandoverDate is null)
                return ServiceResult.Fail("Card number (last 4 digits) and handover date are required to complete.");
        }

        r.CardLast4 = string.IsNullOrEmpty(digits) ? null : digits;
        r.CardValidTo = input.CardValidTo;
        r.HandoverDate = input.HandoverDate;
        r.SalaryDeductionAgreementSigned = input.SalaryDeductionAgreementSigned;
        r.SignedByHolder = input.SignedByHolder;
        r.ProcessorNote = input.ProcessorNote;
        var wasCompleted = r.Status == RequestStatus.Completed;
        if (input.Complete) r.Status = RequestStatus.Completed;
        r.UpdatedAt = DateTime.UtcNow;
        await requests.SaveAsync(r, ct);

        await Audit(user, r.Id, input.Complete && !wasCompleted ? "Completed" : "Processing data updated", null, ct);
        return ServiceResult.Ok(r.Id);
    }

    /// <summary>
    /// Card Office has checked the approved request (a request without an approver: also the requester's declaration) and sends it to
    /// the bank — nothing goes to the bank before. When the mail fails the request stays Approved and the history says so; Card Office
    /// then sends it themselves and records it with <paramref name="byHand"/>.
    /// </summary>
    private async Task<ServiceResult> SendToBankByProcessorAsync(CurrentUserContext user, CardRequest r, bool byHand, CancellationToken ct)
    {
        const string notSendable = "Only an approved request that has not been sent yet can be sent to the bank.";
        if (r.Status != RequestStatus.Approved) return ServiceResult.Fail(notSendable);

        // Claim the request first (atomically), then mail: two processors (or two tabs) can never both send it.
        if (!await requests.TryChangeStatusAsync(r.Id, RequestStatus.Approved, RequestStatus.SentToBank, DateTime.UtcNow, ct))
            return ServiceResult.Fail(notSendable);

        if (byHand)
        {
            await Audit(user, r.Id, "Sent to bank", "Sent by Card Office outside the application", ct);
            return ServiceResult.Ok(r.Id);
        }
        if (await SendToBankAsync(user, r, ct)) return ServiceResult.Ok(r.Id);

        // The mail failed: give the request back, so that it can be sent again or recorded as sent by hand.
        await requests.TryChangeStatusAsync(r.Id, RequestStatus.SentToBank, RequestStatus.Approved, DateTime.UtcNow, ct);
        return ServiceResult.Fail("The mail to the bank could not be sent (see the History). Send the request to the bank yourself, then click \"Mark as sent by hand\".");
    }

    /// <summary>
    /// The bank sends its documents on paper; Card Office records by hand that they have arrived and wait for the holder's signature.
    /// </summary>
    private async Task<ServiceResult> MarkAwaitingSignatureAsync(CurrentUserContext user, CardRequest r, CancellationToken ct)
    {
        if (r.Status != RequestStatus.SentToBank)
            return ServiceResult.Fail("Only a request that was sent to the bank can wait for a signature.");
        r.Status = RequestStatus.AwaitingSignature;
        r.UpdatedAt = DateTime.UtcNow;
        await requests.SaveAsync(r, ct);
        await Audit(user, r.Id, "Waiting for signature", "The bank's documents arrived for signing", ct);
        return ServiceResult.Ok(r.Id);
    }

    public async Task<ServiceResult> AddDocumentAsync(Guid id, string fileName, string contentType, Stream content, CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var r = await requests.GetByIdAsync(id, ct);
        if (r is null || !access.CanView(user, r)) return ServiceResult.Fail("Request not found.");
        var isOwner = access.IsOwner(user, r) && RequestWorkflow.IsEditableByRequester(r.Status);
        if (!isOwner && !access.CanProcess(user, r)) return ServiceResult.Fail("You cannot add documents to this request.");

        var safeName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName)) return ServiceResult.Fail("File name is required.");

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        if (buffer.Length == 0) return ServiceResult.Fail("The file is empty.");
        if (buffer.Length > MaxDocumentBytes) return ServiceResult.Fail("The file is larger than 20 MB.");
        buffer.Position = 0;

        var key = await storage.SaveAsync(id, safeName, buffer, ct);
        var doc = new RequestDocument
        {
            Id = Guid.NewGuid(),
            RequestId = id,
            FileName = safeName,
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
            SizeBytes = buffer.Length,
            StorageKey = key,
            UploadedByUserId = user.UserId,
            UploadedByName = user.DisplayName,
            UploadedAt = DateTime.UtcNow
        };
        await documents.AddAsync(doc, ct);
        await Audit(user, id, "Document added", safeName, ct);
        return ServiceResult.Ok(doc.Id);
    }

    public async Task<(Stream Content, string FileName, string ContentType)?> OpenDocumentAsync(Guid documentId, CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var doc = await documents.GetByIdAsync(documentId, ct);
        if (doc is null) return null;
        var r = await requests.GetByIdAsync(doc.RequestId, ct);
        // Approvers see the attachments of what they decide on; everybody else only their own / all (processor).
        if (r is null || !access.CanView(user, r)) return null;
        var stream = await storage.OpenReadAsync(doc.StorageKey, ct);
        if (stream is null) return null;
        await Audit(user, r.Id, "Document downloaded", doc.FileName, ct);
        return (stream, doc.FileName, doc.ContentType);
    }

    public async Task<ServiceResult> DeleteDocumentAsync(Guid documentId, CancellationToken ct = default)
    {
        var user = currentUser.GetRequired();
        var doc = await documents.GetByIdAsync(documentId, ct);
        if (doc is null) return ServiceResult.Fail("Document not found.");
        var r = await requests.GetByIdAsync(doc.RequestId, ct);
        if (r is null || !access.CanView(user, r)) return ServiceResult.Fail("Document not found.");
        var ownUpload = doc.UploadedByUserId == user.UserId && RequestWorkflow.IsEditableByRequester(r.Status);
        if (!ownUpload && !access.CanProcess(user, r)) return ServiceResult.Fail("You cannot delete this document.");

        await storage.DeleteAsync(doc.StorageKey, ct);
        await documents.DeleteAsync(documentId, ct);
        await Audit(user, r.Id, "Document deleted", doc.FileName, ct);
        return ServiceResult.Ok();
    }

    private async Task<ServiceResult> DecideAsync(Guid id, DecisionInput input, RequestStatus target, string action, CancellationToken ct)
    {
        var user = currentUser.GetRequired();
        var r = await requests.GetByIdAsync(id, ct);
        if (r is null || !access.CanApprove(user, r)) return ServiceResult.Fail("You cannot decide on this request.");
        if (string.IsNullOrWhiteSpace(input.Note)) return ServiceResult.Fail("A note explaining the decision is required.");

        r.Status = target;
        r.DecisionNote = input.Note.Trim();
        r.UpdatedAt = DateTime.UtcNow;
        await requests.SaveAsync(r, ct);
        await Audit(user, r.Id, action, r.DecisionNote, ct);
        await NotifyRequesterAsync(r, $"Your card request #{r.Number}: {action.ToLowerInvariant()}", r.DecisionNote, ct);
        return ServiceResult.Ok(r.Id);
    }

    private async Task<ServiceResult> SubmitInternalAsync(CurrentUserContext user, CardRequest r, CancellationToken ct)
    {
        var errors = await ValidateAsync(user, r, ct);
        if (errors.Count > 0) return ServiceResult.Fail(errors);

        r.Status = RequestWorkflow.StatusAfterSubmit(r);
        r.DecisionNote = null;
        r.UpdatedAt = DateTime.UtcNow;
        await requests.SaveAsync(r, ct);
        await Audit(user, r.Id, "Submitted for approval",
            r.NoApproverNeeded ? "Without an approver — the requester declared that none is needed" : null, ct);
        await AfterSubmitAsync(r, ct);
        return ServiceResult.Ok(r.Id);
    }

    /// <summary>
    /// After a (re)submission the approver waiting now is notified. With nobody to approve the request is Approved and waits for
    /// Card Office, who checks it (and the declaration) before sending it to the bank — nothing goes to the bank here.
    /// </summary>
    private Task AfterSubmitAsync(CardRequest r, CancellationToken ct) =>
        RequestWorkflow.IsPendingApproval(r.Status) ? NotifyApproverAsync(r, ct) : Task.CompletedTask;

    private async Task NotifyApproverAsync(CardRequest r, CancellationToken ct)
    {
        var to = r.Status == RequestStatus.PendingHeadApproval ? r.HeadApproverEmail : r.SupervisorEmail;
        if (string.IsNullOrWhiteSpace(to)) return;

        // The mail is HTML, so what a requester typed is encoded. The link lands on the request after the sign-in.
        var baseUrl = mailRouting.Value.AppBaseUrl.Trim().TrimEnd('/');
        var open = baseUrl.Length > 0
            ? $"<a href=\"{WebUtility.HtmlEncode($"{baseUrl}/requests/{r.Id}")}\">Open the request in CARDEX</a> to approve or reject it."
            : "Open CARDEX to approve or reject it.";
        await TrySendAsync(new MailMessage([to], [],
            $"Card request #{r.Number} awaits your approval",
            $"<p>{WebUtility.HtmlEncode(r.HolderFullName)} ({WebUtility.HtmlEncode(r.CompanyName)}): {WebUtility.HtmlEncode(RequestWorkflow.Label(r.Type).ToLowerInvariant())} request, card type {WebUtility.HtmlEncode(r.CardTypeCode)}.</p><p>{open}</p>", []), r.Id, "Notification to the approver", ct);
    }

    private async Task NotifyRequesterAsync(CardRequest r, string subject, string? body, CancellationToken ct)
    {
        // The card holder, and the person who filed the request when that was somebody else (an assistant who has to act on it).
        var to = new List<string>();
        if (!string.IsNullOrWhiteSpace(r.Email)) to.Add(r.Email);
        var filer = await users.GetByIdAsync(r.RequesterUserId, ct);
        if (filer is not null && !string.IsNullOrWhiteSpace(filer.Email) && !to.Any(e => Same(e, filer.Email))) to.Add(filer.Email);
        if (to.Count == 0) return;
        // The text may come from an approver's note; the mail is HTML, so it is encoded and cannot carry links or markup.
        await TrySendAsync(new MailMessage(to, [], subject, $"<p>{WebUtility.HtmlEncode(body ?? "")}</p>", []), r.Id, "Notification to the requester", ct);
    }

    /// <summary>
    /// Sends a mail after the state change it reports has been saved. A failing mail service must not turn a saved decision into
    /// an error (and cannot be retried by repeating the decision), so the failure is written to the request's history instead.
    /// </summary>
    private async Task<bool> TrySendAsync(MailMessage message, Guid requestId, string what, CancellationToken ct)
    {
        try
        {
            await mail.SendAsync(message, ct);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var reason = $"{ex.GetType().Name}: {ex.Message}";
            await audit.AddAsync(new AuditEntry
            {
                Id = Guid.NewGuid(), RequestId = requestId, At = DateTime.UtcNow, UserId = null, UserName = "System",
                Action = $"{what} failed", Detail = reason.Length > 500 ? reason[..500] : reason
            }, ct);
            return false;
        }
    }

    private async Task<bool> SendToBankAsync(CurrentUserContext user, CardRequest r, CancellationToken ct)
    {
        var routing = mailRouting.Value;
        var attachments = new List<MailAttachment>();
        foreach (var d in await documents.ListByRequestAsync(r.Id, ct))
        {
            await using var s = await storage.OpenReadAsync(d.StorageKey, ct);
            if (s is null) continue;
            using var ms = new MemoryStream();
            await s.CopyToAsync(ms, ct);
            attachments.Add(new MailAttachment(d.FileName, ms.ToArray()));
        }
        var body = $"Approved request ({RequestWorkflow.Label(r.Type)}). Card type: {r.CardTypeCode}. Weekly limit total: {r.WeeklyLimitTotal:N0}.";
        if (r.Type == RequestType.Change)
        {
            var target = r.TargetRequestId is { } tid ? await requests.GetByIdAsync(tid, ct) : null;
            var parts = new List<string>();
            if (r.BlockCard) parts.Add("BLOCK THE CARD");
            if (r.ResetBankingPassword) parts.Add("reset the internet banking password");
            if (target is not null)
                parts.AddRange(RequestChanges.Diff(CardRequestMapper.ToInput(target), CardRequestMapper.ToInput(r)).Select(l => $"{l.Field}: {l.Original} -> {l.Requested}"));
            if (r.LimitChange == LimitChangeKind.Temporary) parts.Add($"temporary limit {r.TemporaryFrom:yyyy-MM-dd} to {r.TemporaryTo:yyyy-MM-dd}");
            body = $"Approved change of card #{target?.Number} (...{target?.CardLast4}): " + string.Join("; ", parts);
        }
        // The mail is HTML: what people typed (names, changed values) must not become markup.
        var sent = await TrySendAsync(new MailMessage([routing.BankAddress], [routing.ProcessorAddress],
            $"{RequestWorkflow.Label(r.Type)} #{r.Number} - {r.HolderFullName} ({r.CompanyName})", $"<p>{WebUtility.HtmlEncode(body)}</p>", attachments), r.Id, "Sending to bank", ct);
        if (sent) await Audit(user, r.Id, "Sent to bank", $"{routing.BankAddress} (cc {routing.ProcessorAddress}), {attachments.Count} attachment(s)", ct);
        return sent;
    }

    // ── Change / re-issue requests ──────────────────────────

    /// <summary>
    /// Change and new-card-after-block requests refer to an issued card the user owns (processors: any card).
    /// A change takes company and card type from the card; it cannot target a blocked card.
    /// A re-issue needs a blocked card that has no re-issue request yet.
    /// </summary>
    private async Task<string?> BindTargetAsync(CurrentUserContext user, CardRequestInput input, CardRequest r, CancellationToken ct)
    {
        if (input.TargetRequestId is not { } targetId) return "Choose the card the request refers to.";
        var target = await requests.GetByIdAsync(targetId, ct);
        if (target is null || !target.IsIssuedCard) return "The card was not found.";
        if (!access.IsOwner(user, target) && !RolePermissions.CanProcess(user.Role)) return "The card was not found.";

        if (input.Type == RequestType.Change)
        {
            if (target.IsBlocked) return "The card is blocked, it cannot be changed.";
            if ((await requests.ListAllAsync(ct)).Any(x => x.TargetRequestId == target.Id && x.Type == RequestType.Change
                    && x.Status is not (RequestStatus.Completed or RequestStatus.Rejected)))
                return "There is already an open change request for this card.";
            input.CompanyCode = target.CompanyCode;
            input.CardTypeCode = target.CardTypeCode;
        }
        else if (input.Type == RequestType.NewAfterBlock)
        {
            if (!target.IsBlocked) return "A new card after a block needs a blocked card.";
            if ((await requests.ListAllAsync(ct)).Any(x => x.TargetRequestId == target.Id && x.Type == RequestType.NewAfterBlock && x.Status != RequestStatus.Rejected))
                return "A request for a new card after this block already exists.";
        }
        else return "Unsupported request type.";

        r.TargetRequestId = target.Id;
        return null;
    }

    /// <summary>Drops change details that do not apply (limit kind without a limit change, dates of a permanent change).</summary>
    private static void NormalizeChange(CardRequest r)
    {
        if (r.Type != RequestType.Change) return;
        if (r.LimitChange != LimitChangeKind.Temporary) { r.TemporaryFrom = null; r.TemporaryTo = null; }
    }

    private static void AddApproverProblem(List<string> errors, string who, SignInEligibility eligibility, string email) =>
        AddPersonProblem(errors, who, "approve", eligibility, email);

    private static void AddPersonProblem(List<string> errors, string who, string toDoWhat, SignInEligibility eligibility, string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return;
        switch (eligibility)
        {
            case SignInEligibility.NotAllowed:
                errors.Add($"The {who}'s e-mail address is not from a company that may use the application, so the {who} could not sign in to {toDoWhat}. Ask an administrator to add the company's e-mail domain (Administration → Allowed domains).");
                break;
            case SignInEligibility.Deactivated:
                errors.Add($"The {who}'s account is deactivated, so the {who} could not sign in to {toDoWhat}. Ask an administrator to activate it or choose another person.");
                break;
        }
    }

    /// <summary>Full-data rules plus, for a change, the rules that compare it with the card.</summary>
    private async Task<List<string>> ValidateAsync(CurrentUserContext user, CardRequest r, CancellationToken ct)
    {
        var errors = CardRequestValidator.Validate(r);

        // A card for somebody else needs the assistant function; that person must be from a company that may use the application.
        if (!access.CanRequestFor(user, r.Email))
            errors.Add("You can request a card only for yourself — the card holder's e-mail must be yours. To request cards for other people, ask an administrator for the assistant function.");
        else if (!Same(r.Email, user.Email))
            AddPersonProblem(errors, "card holder", "use the card in the application", await signInPolicy.GetEligibilityAsync(r.Email, ct), r.Email);

        if (!r.NoApproverNeeded)
        {
            if (Same(r.SupervisorEmail, user.Email)) errors.Add("You cannot be your own approver.");
            // The approvers must be able to sign in to decide, otherwise the request would wait for them forever.
            AddApproverProblem(errors, "approver", await signInPolicy.GetEligibilityAsync(r.SupervisorEmail, ct), r.SupervisorEmail);
        }
        // Whoever files the request (an assistant for somebody else, too) never approves it.
        if (r.ECommerce && Same(r.HeadApproverEmail, user.Email)) errors.Add("You cannot be the e-commerce approver of a request you file.");
        if (r.ECommerce) AddApproverProblem(errors, "e-commerce approver", await signInPolicy.GetEligibilityAsync(r.HeadApproverEmail, ct), r.HeadApproverEmail);

        if (r.Type == RequestType.Change)
        {
            var target = r.TargetRequestId is { } id ? await requests.GetByIdAsync(id, ct) : null;
            if (target is null) { errors.Add("The card was not found."); return errors; }
            var original = CardRequestMapper.ToInput(target);
            var requested = CardRequestMapper.ToInput(r);
            requested.BlockCard = r.BlockCard;
            requested.ResetBankingPassword = r.ResetBankingPassword;
            requested.IssueNewAfterBlock = r.IssueNewAfterBlock;
            requested.LimitChange = r.LimitChange;
            requested.TemporaryFrom = r.TemporaryFrom;
            requested.TemporaryTo = r.TemporaryTo;
            errors.AddRange(RequestChanges.Validate(original, requested, DateOnly.FromDateTime(DateTime.UtcNow)));
        }
        return errors;
    }

    /// <summary>Completes (or just annotates) a change: the standing data of the card is updated; a block may prepare a re-issue request.</summary>
    private async Task<ServiceResult> ProcessChangeAsync(CurrentUserContext user, CardRequest r, ProcessingInput input, CancellationToken ct)
    {
        if (input.Complete && !RequestWorkflow.CanBeCompleted(r.Status))
            return ServiceResult.Fail("Only a request that was sent to the bank can be completed.");

        r.ProcessorNote = input.ProcessorNote;
        var finishing = input.Complete && RequestWorkflow.CanBeCompleted(r.Status);

        if (finishing)
        {
            var target = r.TargetRequestId is { } id ? await requests.GetByIdAsync(id, ct) : null;
            if (target is null || !target.IsIssuedCard) return ServiceResult.Fail("The card of this change was not found.");
            if (target.IsBlocked) return ServiceResult.Fail("The card is already blocked.");

            var original = CardRequestMapper.ToInput(target);
            var lines = RequestChanges.Diff(original, CardRequestMapper.ToInput(r));

            // Standing data always follows the change; limits only when the change is permanent.
            target.FirstName = r.FirstName; target.LastName = r.LastName; target.Email = r.Email; target.Mobile = r.Mobile;
            target.JobPosition = r.JobPosition;
            target.MainAccount = new AccountAssignment { AccountNumber = r.MainAccount.AccountNumber, Currency = r.MainAccount.Currency };
            target.AssignedAccounts = r.AssignedAccounts.Select(a => new AccountAssignment { AccountNumber = a.AccountNumber, Currency = a.Currency }).ToList();
            target.SupervisorName = r.SupervisorName; target.SupervisorEmail = r.SupervisorEmail; target.SupervisorPhone = r.SupervisorPhone;
            target.NoApproverNeeded = r.NoApproverNeeded;
            target.ECommerce = r.ECommerce; target.HeadApproverEmail = r.HeadApproverEmail;
            if (r.LimitChange == LimitChangeKind.Permanent)
            {
                target.WeeklyLimitCash = r.WeeklyLimitCash; target.WeeklyLimitNonCash = r.WeeklyLimitNonCash; target.WeeklyLimitTotal = r.WeeklyLimitTotal;
            }
            if (r.BlockCard)
            {
                target.IsBlocked = true;
                target.BlockedAt = DateOnly.FromDateTime(DateTime.UtcNow);
            }
            target.UpdatedAt = DateTime.UtcNow;
            await requests.SaveAsync(target, ct);

            var detail = string.Join("; ", lines.Select(l => $"{l.Field}: {l.Original} -> {l.Requested}"));
            await Audit(user, target.Id, $"Changed by request #{r.Number}", string.IsNullOrEmpty(detail) ? null : detail, ct);
            if (r.BlockCard) await Audit(user, target.Id, "Card blocked", $"Request #{r.Number}", ct);
            if (r.ResetBankingPassword) await Audit(user, target.Id, "Internet banking password reset requested", $"Request #{r.Number}", ct);
            if (r.LimitChange == LimitChangeKind.Temporary)
                await Audit(user, target.Id, "Temporary limit", $"{r.WeeklyLimitTotal:N0} from {r.TemporaryFrom:yyyy-MM-dd} to {r.TemporaryTo:yyyy-MM-dd} (request #{r.Number})", ct);

            if (r.BlockCard && r.IssueNewAfterBlock) await PrepareReissueAsync(user, r, target, ct);
            r.Status = RequestStatus.Completed;
        }

        r.UpdatedAt = DateTime.UtcNow;
        await requests.SaveAsync(r, ct);
        await Audit(user, r.Id, finishing ? "Completed" : "Processing data updated", null, ct);
        return ServiceResult.Ok(r.Id);
    }

    /// <summary>After a block with "issue a new card": a ready-to-submit request, copied from the blocked card, waits for the holder.</summary>
    private async Task PrepareReissueAsync(CurrentUserContext user, CardRequest change, CardRequest blocked, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var reissue = new CardRequest
        {
            Type = RequestType.NewAfterBlock,
            Status = RequestStatus.New,
            CreatedAt = now,
            UpdatedAt = now,
            RequesterUserId = change.RequesterUserId,
            TargetRequestId = blocked.Id,
            CompanyCode = blocked.CompanyCode,
            CompanyName = blocked.CompanyName,
            MainAccount = new AccountAssignment { AccountNumber = blocked.MainAccount.AccountNumber, Currency = blocked.MainAccount.Currency },
            AssignedAccounts = blocked.AssignedAccounts.Select(a => new AccountAssignment { AccountNumber = a.AccountNumber, Currency = a.Currency }).ToList(),
            FirstName = blocked.FirstName, LastName = blocked.LastName, Email = blocked.Email, Mobile = blocked.Mobile, JobPosition = blocked.JobPosition,
            SupervisorName = blocked.SupervisorName, SupervisorEmail = blocked.SupervisorEmail, SupervisorPhone = blocked.SupervisorPhone,
            NoApproverNeeded = blocked.NoApproverNeeded,
            CardTypeCode = blocked.CardTypeCode,
            WeeklyLimitCash = blocked.WeeklyLimitCash, WeeklyLimitNonCash = blocked.WeeklyLimitNonCash, WeeklyLimitTotal = blocked.WeeklyLimitTotal,
            ECommerce = blocked.ECommerce, HeadApproverEmail = blocked.HeadApproverEmail
        };
        await requests.SaveAsync(reissue, ct);
        await Audit(user, reissue.Id, "Request created", $"#{reissue.Number} · prepared after the block of card #{blocked.Number}", ct);
        await NotifyRequesterAsync(reissue, $"Card #{blocked.Number} was blocked — new card request #{reissue.Number} is ready",
            "A request for a new card has been prepared for you. Open CARDEX, check it and submit it for approval. Within 10 days after the block no new documents are required.", ct);
    }

    private IReadOnlyList<CardRequestRow> BuildRows(IReadOnlyList<CardRequest> list, CurrentUserContext user)
    {
        var byId = list.ToDictionary(r => r.Id);
        var reissued = list.Where(r => r.Type == RequestType.NewAfterBlock && r.Status != RequestStatus.Rejected && r.TargetRequestId is not null)
            .Select(r => r.TargetRequestId!.Value).ToHashSet();

        return list.OrderByDescending(r => r.UpdatedAt).Select(r =>
        {
            var row = CardRequestMapper.ToRow(r, access.CanEdit(user, r));
            var mayAct = access.IsOwner(user, r) || RolePermissions.CanProcess(user.Role);
            row.CanChange = r.IsIssuedCard && !r.IsBlocked && mayAct;
            row.CanReissue = r.IsIssuedCard && r.IsBlocked && !reissued.Contains(r.Id) && mayAct;
            if (r.TargetRequestId is { } t && byId.TryGetValue(t, out var target)) row.CardLast4 = target.CardLast4;
            return row;
        }).ToList();
    }

    private static bool Same(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && string.Equals(a.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

    private async Task<string> ResolveCompanyNameAsync(string code, CancellationToken ct)
    {
        var companies = await clubRegistry.GetCompaniesAsync(ct);
        return companies.FirstOrDefault(c => string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase))?.Name ?? code;
    }

    private Task Audit(CurrentUserContext user, Guid requestId, string action, string? detail, CancellationToken ct) =>
        audit.AddAsync(new AuditEntry
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            At = DateTime.UtcNow,
            UserId = user.UserId,
            UserName = user.DisplayName,
            Action = action,
            Detail = detail
        }, ct);
}
