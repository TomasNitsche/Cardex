using Cardex.Application;
using Cardex.Application.DTOs;
using Cardex.Application.Mappings;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;
using Cardex.Web.Components.Shared;
using Cardex.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Cardex.Web.Components.Pages;

public partial class RequestForm
{
    private sealed record Option(string Value, string Text);

    private static readonly List<Option> _limitKinds =
    [
        new("Permanent", "Permanent"),
        new("Temporary", "Temporary (from – to)")
    ];

    private static int MaxAssignedAccounts => CardRequest.MaxAssignedAccounts;

    [Inject] private CardexApiClient Api { get; set; } = null!;
    [Inject] private NavigationManager Nav { get; set; } = null!;

    [Parameter] public Guid? Id { get; set; }
    /// <summary>Creating a change / re-issue: the issued card the request refers to.</summary>
    [Parameter] public Guid? TargetId { get; set; }
    [Parameter] public string? Mode { get; set; }
    /// <summary>Set after a create whose attachments failed to upload: the request exists, the user only has to add the files again.</summary>
    [SupplyParameterFromQuery] public bool UploadFailed { get; set; }

    private CardRequestInput? _original;
    private int? _targetNumber;
    private CardRequestInput _m = new();
    private CardRequestDetail? _detail;
    private List<CompanyDto> _companies = [];
    private List<BankAccountDto> _accounts = [];
    private List<CardTypeDto> _cardTypes = [];
    private readonly List<IBrowserFile> _pendingFiles = [];
    private List<string> _errors = [];
    private string? _loadError;
    private bool _loading = true;
    private bool _busy;
    /// <summary>The approver was prefilled from the company directory (a suggestion — the requester may name somebody else).</summary>
    private bool _approverFromDirectory;
    private bool _lockHeadApprover;
    private HolderProfileDto _profile = new();
    /// <summary>The user has the assistant function: a new request is for somebody else unless they choose themselves.</summary>
    private bool _isAssistant;
    private bool _forMyself = true;
    private string _myEmail = "";
    private static readonly List<Option> _holderChoices = [new("other", "Someone else"), new("me", "Myself")];
    private string HolderChoice => _forMyself ? "me" : "other";

    private bool IsChange => _m.Type == RequestType.Change;
    private bool IsReissue => _m.Type == RequestType.NewAfterBlock;
    private bool IsNew => Id is null;
    private bool IsFreshNewCard => IsNew && TargetId is null;
    private bool LimitsDiffer => _original is not null && RequestChanges.LimitsDiffer(_original, _m);
    private List<ChangeLineDto> ChangeLines => _original is null ? [] : RequestChanges.Diff(_original, _m);
    private bool CanSaveAsDraft => IsNew || _detail?.Status is RequestStatus.New or RequestStatus.ReturnedForCompletion;
    private CardTypeDto? CurrentCardType => _cardTypes.FirstOrDefault(t => t.Code == _m.CardTypeCode);
    private List<Option> AccountOptions => _accounts.Select(a => new Option(a.AccountNumber, $"{a.AccountNumber} ({a.Currency})")).ToList();

    private string Heading => IsChange ? (IsNew ? "Change or block a card" : "Edit card change")
        : IsReissue ? (IsNew ? "New card after block" : "Edit new-card request")
        : IsNew ? "New card request" : "Edit card request";

    private IReadOnlyList<Crumb> Crumbs => [new("Cardex", "/"), new(IsNew ? Heading : $"Request #{_detail?.Number}")];

    private string? LimitWarning
    {
        get
        {
            if (_m.WeeklyLimitTotal > _m.WeeklyLimitCash + _m.WeeklyLimitNonCash) return "Total cannot exceed cash + non-cash.";
            if (CurrentCardType is { } t && _m.WeeklyLimitTotal > t.MaxTotalLimit) return $"Maximum for {t.Name} is {t.MaxTotalLimit:N0}.";
            return null;
        }
    }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _companies = (await Api.GetCompaniesAsync()).ToList();
            _cardTypes = (await Api.GetCardTypesAsync()).ToList();
            var profile = await Api.GetProfileAsync();
            _profile = profile;
            var me = await Api.GetMeAsync();
            _isAssistant = me?.IsAssistant == true;
            _myEmail = me?.Email ?? "";
            _approverFromDirectory = !string.IsNullOrWhiteSpace(profile.SupervisorEmail);
            _lockHeadApprover = !string.IsNullOrWhiteSpace(profile.HeadApproverEmail);

            if (TargetId is not null)
            {
                var target = await Api.GetRequestAsync(TargetId.Value);
                var wantsChange = string.Equals(Mode, "change", StringComparison.OrdinalIgnoreCase);
                var wantsReissue = string.Equals(Mode, "reissue", StringComparison.OrdinalIgnoreCase);
                var issued = target is { Status: RequestStatus.Completed } && target.Type != RequestType.Change;
                if (!issued || (!wantsChange && !wantsReissue) || (wantsChange && target!.IsBlocked) || (wantsReissue && !target!.IsBlocked))
                {
                    Nav.NavigateTo("/not-found");
                    return;
                }
                _original = CardRequestMapper.ToInput(target!);
                _targetNumber = target!.Number;
                _m = CardRequestMapper.ToInput(target);
                _m.Type = wantsChange ? RequestType.Change : RequestType.NewAfterBlock;
                _m.TargetRequestId = target.Id;
                _approverFromDirectory = false;
                _lockHeadApprover = false;
            }
            else if (IsNew)
            {
                _m = new CardRequestInput
                {
                    CompanyCode = profile.CompanyCode,
                    HeadApproverEmail = profile.HeadApproverEmail,
                    CardTypeCode = _cardTypes.FirstOrDefault()?.Code ?? ""
                };
                // An assistant usually requests for other people: the form starts empty instead of with their own data.
                SetHolder(!_isAssistant);
                ApplyCardTypeDefaults();
            }
            else
            {
                _detail = await Api.GetRequestAsync(Id!.Value);
                if (_detail is null) { Nav.NavigateTo("/not-found"); return; }
                if (!_detail.CanEdit) { Nav.NavigateTo($"/requests/{Id}"); return; }
                _m = CardRequestMapper.ToInput(_detail);
                if (_detail.Type == RequestType.Change && _detail.TargetRequestId is { } originalId)
                {
                    var target = await Api.GetRequestAsync(originalId);
                    if (target is not null) { _original = CardRequestMapper.ToInput(target); _targetNumber = target.Number; }
                }
                _approverFromDirectory = false;
                if (_detail.Type != RequestType.New) _lockHeadApprover = false;
            }

            if (!string.IsNullOrWhiteSpace(_m.CompanyCode))
                _accounts = (await Api.GetAccountsAsync(_m.CompanyCode)).ToList();
            if (IsFreshNewCard && _accounts.Count > 0)
                SetAccount(_m.MainAccount, _accounts[0].AccountNumber);
        }
        catch (Exception ex)
        {
            _loadError = $"The form could not be loaded: {ex.Message}";
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task OnCompanyChanged(string? code)
    {
        _m.CompanyCode = code ?? "";
        _m.MainAccount = new AccountDto();
        _m.AssignedAccounts.Clear();
        _accounts = string.IsNullOrWhiteSpace(_m.CompanyCode) ? [] : (await Api.GetAccountsAsync(_m.CompanyCode)).ToList();
        if (_accounts.Count > 0) SetAccount(_m.MainAccount, _accounts[0].AccountNumber);
    }

    private void OnHolderChoiceChanged(string? value) => SetHolder(value == "me");

    /// <summary>
    /// Fills the holder and the approver: for the user themselves from their profile (approver from the directory), for somebody
    /// else empty — the user's own supervisor is not the other person's approver.
    /// </summary>
    private void SetHolder(bool forMyself)
    {
        _forMyself = forMyself;
        var p = forMyself ? _profile : new HolderProfileDto();
        _m.FirstName = p.FirstName;
        _m.LastName = p.LastName;
        // The holder e-mail of one's own card is the address the person signed in with (the directory may hold an alias).
        _m.Email = forMyself ? (string.IsNullOrWhiteSpace(_myEmail) ? p.Email : _myEmail) : "";
        _m.Mobile = p.Mobile;
        _m.JobPosition = p.JobPosition;
        _m.SupervisorName = p.SupervisorName;
        _m.SupervisorEmail = p.SupervisorEmail;
        _m.SupervisorPhone = p.SupervisorPhone;
        _approverFromDirectory = forMyself && !string.IsNullOrWhiteSpace(p.SupervisorEmail);
    }

    private void SetAccount(AccountDto target, string? number)
    {
        var account = _accounts.FirstOrDefault(a => a.AccountNumber == number);
        target.AccountNumber = account?.AccountNumber ?? "";
        target.Currency = account?.Currency ?? "";
    }

    private void OnLimitKindChanged(string? value) =>
        _m.LimitChange = Enum.TryParse<LimitChangeKind>(value, out var kind) ? kind : null;

    private void OnCardTypeChanged(string? code)
    {
        _m.CardTypeCode = code ?? "";
        ApplyCardTypeDefaults();
    }

    private void ApplyCardTypeDefaults()
    {
        if (CurrentCardType is not { } t) return;
        _m.WeeklyLimitCash = t.DefaultCash;
        _m.WeeklyLimitNonCash = t.DefaultNonCash;
        _m.WeeklyLimitTotal = t.DefaultTotal;
    }

    private void OnFilesSelected(InputFileChangeEventArgs e)
    {
        foreach (var f in e.GetMultipleFiles(10)) _pendingFiles.Add(f);
    }

    private async Task DeleteDocument(DocumentDto doc)
    {
        var result = await Api.DeleteDocumentAsync(doc.Id);
        if (!result.Success) { _errors = result.Errors; return; }
        _detail = await Api.GetRequestAsync(Id!.Value);
    }

    private async Task SaveAsync(bool submit)
    {
        _busy = true;
        _errors = [];
        try
        {
            _m.Submit = submit;
            var result = IsNew ? await Api.CreateAsync(_m) : await Api.UpdateAsync(Id!.Value, _m);
            if (!result.Success) { _errors = result.Errors; return; }

            var requestId = Id ?? result.Id!.Value;
            foreach (var file in _pendingFiles)
            {
                await using var stream = file.OpenReadStream(20 * 1024 * 1024);
                var upload = await Api.UploadDocumentAsync(requestId, file.Name, file.ContentType, stream);
                if (!upload.Success) _errors.AddRange(upload.Errors.Select(x => $"{file.Name}: {x}"));
            }

            if (_errors.Count > 0)
            {
                // The request itself is saved; stay on the edit page so the user can retry the failed uploads.
                _pendingFiles.Clear();
                if (IsNew) Nav.NavigateTo($"/requests/{requestId}/edit?uploadFailed=true");
                return;
            }
            Nav.NavigateTo("/");
        }
        catch (Exception ex)
        {
            _errors = [$"Saving failed: {ex.Message}"];
        }
        finally
        {
            _busy = false;
        }
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:N0} kB",
        _ => $"{bytes / 1024.0 / 1024.0:N1} MB"
    };
}
