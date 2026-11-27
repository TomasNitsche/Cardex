using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cardex.Api.Controllers;

/// <summary>
/// Called by Cardex.Web on behalf of a person who is signing in (no user context yet; the shared API key protects it).
/// The web app turns a successful verification into its own sign-in cookie.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController(ISignInService signIn) : ControllerBase
{
    [HttpPost("code")]
    public async Task<ActionResult<SignInCodeResponse>> RequestCode(SignInCodeRequest request, CancellationToken ct) =>
        Ok(await signIn.RequestCodeAsync(request, ct));

    [HttpPost("verify")]
    public async Task<ActionResult<SignInVerifyResponse>> Verify(SignInVerifyRequest request, CancellationToken ct) =>
        Ok(await signIn.VerifyCodeAsync(request, ct));

    /// <summary>Called by the web app after Microsoft verified the person (see the sign-in with Microsoft in Cardex.Web).</summary>
    [HttpPost("microsoft")]
    public async Task<ActionResult<SignInVerifyResponse>> VerifiedByMicrosoft(SignInVerifiedRequest request, CancellationToken ct) =>
        Ok(await signIn.SignInVerifiedAsync(request, ct));
}
