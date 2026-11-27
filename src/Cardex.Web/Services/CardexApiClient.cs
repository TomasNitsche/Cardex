using System.Net;
using System.Net.Http.Json;
using Cardex.Application.DTOs;

namespace Cardex.Web.Services;

public sealed class CardexApiClient
{
    public const string UserIdHeader = "X-Cardex-User-Id";

    private readonly HttpClient http;

    /// <summary>The person is identified once per client: a client lives as long as the component (or circuit scope) that asked for it.</summary>
    public CardexApiClient(HttpClient http, WebUserAccessor user)
    {
        this.http = http;
        if (user.UserId is { } id) http.DefaultRequestHeaders.TryAddWithoutValidation(UserIdHeader, id.ToString());
    }

    // ── Requests ────────────────────────────────────────────
    public async Task<IReadOnlyList<CardRequestRow>> GetMineAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<CardRequestRow>>("api/requests/mine", ct) ?? [];

    public async Task<IReadOnlyList<CardRequestRow>> GetAllAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<CardRequestRow>>("api/requests", ct) ?? [];

    public async Task<IReadOnlyList<CardRequestRow>> GetApprovalsAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<CardRequestRow>>("api/requests/approvals", ct) ?? [];

    public async Task<IReadOnlyList<ApprovalHistoryRow>> GetApprovalHistoryAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<ApprovalHistoryRow>>("api/requests/approvals/history", ct) ?? [];

    public async Task<CardRequestDetail?> GetRequestAsync(Guid id, CancellationToken ct = default)
    {
        var response = await http.GetAsync($"api/requests/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CardRequestDetail>(ct);
    }

    public Task<ServiceResult> CreateAsync(CardRequestInput input, CancellationToken ct = default) =>
        SendAsync(() => http.PostAsJsonAsync("api/requests", input, ct), ct);

    public Task<ServiceResult> UpdateAsync(Guid id, CardRequestInput input, CancellationToken ct = default) =>
        SendAsync(() => http.PutAsJsonAsync($"api/requests/{id}", input, ct), ct);

    public Task<ServiceResult> SubmitAsync(Guid id, CancellationToken ct = default) =>
        SendAsync(() => http.PostAsync($"api/requests/{id}/submit", null, ct), ct);

    public Task<ServiceResult> ApproveAsync(Guid id, string? note, CancellationToken ct = default) =>
        SendAsync(() => http.PostAsJsonAsync($"api/requests/{id}/approve", new DecisionInput { Note = note }, ct), ct);

    public Task<ServiceResult> RejectAsync(Guid id, string? note, CancellationToken ct = default) =>
        SendAsync(() => http.PostAsJsonAsync($"api/requests/{id}/reject", new DecisionInput { Note = note }, ct), ct);

    public Task<ServiceResult> ReturnAsync(Guid id, string? note, CancellationToken ct = default) =>
        SendAsync(() => http.PostAsJsonAsync($"api/requests/{id}/return", new DecisionInput { Note = note }, ct), ct);

    public Task<ServiceResult> ProcessAsync(Guid id, ProcessingInput input, CancellationToken ct = default) =>
        SendAsync(() => http.PutAsJsonAsync($"api/requests/{id}/processing", input, ct), ct);

    public async Task<ServiceResult> UploadDocumentAsync(Guid requestId, string fileName, string contentType, Stream content, CancellationToken ct = default)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        buffer.Position = 0;
        using var form = new MultipartFormDataContent();
        using var file = new StreamContent(buffer);
        if (!string.IsNullOrWhiteSpace(contentType)) file.Headers.ContentType = new(contentType);
        form.Add(file, "file", fileName);
        // The request itself is already saved at this point, so a failing upload is reported, not thrown.
        try
        {
            return await SendAsync(() => http.PostAsync($"api/requests/{requestId}/documents", form, ct), ct);
        }
        catch (HttpRequestException ex)
        {
            return ServiceResult.Fail($"the file could not be stored ({(int?)ex.StatusCode ?? 0})");
        }
    }

    public Task<ServiceResult> DeleteDocumentAsync(Guid documentId, CancellationToken ct = default) =>
        SendAsync(() => http.DeleteAsync($"api/requests/documents/{documentId}", ct), ct);

    public async Task<(byte[] Content, string ContentType, string FileName)> DownloadDocumentAsync(Guid documentId, CancellationToken ct = default)
    {
        var response = await http.GetAsync($"api/requests/documents/{documentId}", ct);
        response.EnsureSuccessStatusCode();
        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        var name = response.Content.Headers.ContentDisposition?.FileNameStar
                   ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "document";
        return (bytes, response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream", name);
    }

    // ── Users and roles (administrators) ───────────────────
    public async Task<IReadOnlyList<UserAdminDto>> GetUsersAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<UserAdminDto>>("api/users", ct) ?? [];

    public Task<ServiceResult> CreateUserAsync(UserAdminInput input, CancellationToken ct = default) =>
        SendAsync(() => http.PostAsJsonAsync("api/users", input, ct), ct);

    public Task<ServiceResult> UpdateUserAsync(Guid id, UserAdminInput input, CancellationToken ct = default) =>
        SendAsync(() => http.PutAsJsonAsync($"api/users/{id}", input, ct), ct);

    public Task<ServiceResult> UnlinkMicrosoftAsync(Guid id, CancellationToken ct = default) =>
        SendAsync(() => http.PostAsync($"api/users/{id}/unlink-microsoft", null, ct), ct);

    // ── Allowed e-mail domains (administrators) ────────────
    public async Task<IReadOnlyList<AllowedDomainDto>> GetAllowedDomainsAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<AllowedDomainDto>>("api/allowed-domains", ct) ?? [];

    public Task<ServiceResult> CreateAllowedDomainAsync(AllowedDomainInput input, CancellationToken ct = default) =>
        SendAsync(() => http.PostAsJsonAsync("api/allowed-domains", input, ct), ct);

    public Task<ServiceResult> UpdateAllowedDomainAsync(Guid id, AllowedDomainInput input, CancellationToken ct = default) =>
        SendAsync(() => http.PutAsJsonAsync($"api/allowed-domains/{id}", input, ct), ct);

    // ── Sign-in (called by the sign-in page, before there is a user) ──
    public async Task<SignInCodeResponse> RequestSignInCodeAsync(SignInCodeRequest request, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync("api/auth/code", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SignInCodeResponse>(ct) ?? new();
    }

    public async Task<SignInVerifyResponse> VerifySignInCodeAsync(SignInVerifyRequest request, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync("api/auth/verify", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SignInVerifyResponse>(ct) ?? new();
    }

    /// <summary>Microsoft has verified this identity: the API decides whether the person may use CARDEX and returns the account.</summary>
    public async Task<SignInVerifyResponse> SignInWithMicrosoftAsync(SignInVerifiedRequest request, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync("api/auth/microsoft", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SignInVerifyResponse>(ct) ?? new();
    }

    // ── Lookups ─────────────────────────────────────────────
    public async Task<CurrentUserDto?> GetMeAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<CurrentUserDto>("api/lookups/me", ct);

    public async Task<HolderProfileDto> GetProfileAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<HolderProfileDto>("api/lookups/profile", ct) ?? new();

    public async Task<IReadOnlyList<CompanyDto>> GetCompaniesAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<CompanyDto>>("api/lookups/companies", ct) ?? [];

    public async Task<IReadOnlyList<BankAccountDto>> GetAccountsAsync(string companyCode, CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<BankAccountDto>>($"api/lookups/companies/{Uri.EscapeDataString(companyCode)}/accounts?cardOnly=true", ct) ?? [];

    public async Task<IReadOnlyList<CardTypeDto>> GetCardTypesAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<CardTypeDto>>("api/lookups/card-types", ct) ?? [];

    private static async Task<ServiceResult> SendAsync(Func<Task<HttpResponseMessage>> send, CancellationToken ct)
    {
        var response = await send();
        if (response.StatusCode == HttpStatusCode.Forbidden)
            return ServiceResult.Fail("You are not allowed to do this.");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ServiceResult>(ct) ?? ServiceResult.Fail("Empty response from the server.");
    }
}
