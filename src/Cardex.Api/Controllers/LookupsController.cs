using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cardex.Api.Controllers;

[ApiController]
[Route("api/lookups")]
public class LookupsController(ILookupService lookups) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserDto>> Me(CancellationToken ct) => Ok(await lookups.GetMeAsync(ct));

    [HttpGet("profile")]
    public async Task<ActionResult<HolderProfileDto>> Profile(CancellationToken ct) => Ok(await lookups.GetMyProfileAsync(ct));

    [HttpGet("companies")]
    public async Task<ActionResult<IReadOnlyList<CompanyDto>>> Companies(CancellationToken ct) => Ok(await lookups.GetCompaniesAsync(ct));

    [HttpGet("companies/{code}/accounts")]
    public async Task<ActionResult<IReadOnlyList<BankAccountDto>>> Accounts(string code, [FromQuery] bool cardOnly = true, CancellationToken ct = default) =>
        Ok(await lookups.GetAccountsAsync(code, cardOnly, ct));

    [HttpGet("card-types")]
    public ActionResult<IReadOnlyList<CardTypeDto>> CardTypes() => Ok(lookups.GetCardTypes());
}
