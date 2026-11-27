using System.Security.Cryptography;
using System.Text;

namespace Cardex.Api.Middleware;

/// <summary>
/// The API trusts the identity the web app sends, so only the web app may call it: every /api request must carry the
/// shared key (Api:SharedKey). Without a configured key nothing is checked — allowed in Development only; the
/// application refuses to start outside Development without one (see Program.cs).
/// </summary>
public sealed class ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
{
    public const string ApiKeyHeader = "X-Cardex-Api-Key";

    public async Task InvokeAsync(HttpContext context)
    {
        var expected = configuration["Api:SharedKey"];
        if (!string.IsNullOrEmpty(expected) && context.Request.Path.StartsWithSegments("/api"))
        {
            var given = context.Request.Headers[ApiKeyHeader].ToString();
            // Hashing first makes the comparison constant-time and independent of the lengths.
            var ok = CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(given)), SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
            if (!ok)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = "Unauthorized" });
                return;
            }
        }

        await next(context);
    }
}
