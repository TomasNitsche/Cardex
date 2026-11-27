namespace Cardex.Web.Services;

/// <summary>Adds the shared key that lets the API recognise the web app (the API trusts the identity the web app sends).</summary>
public sealed class ApiKeyDelegatingHandler(string? apiKey) : DelegatingHandler
{
    public const string ApiKeyHeader = "X-Cardex-Api-Key";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(apiKey))
            request.Headers.TryAddWithoutValidation(ApiKeyHeader, apiKey);
        return base.SendAsync(request, cancellationToken);
    }
}
