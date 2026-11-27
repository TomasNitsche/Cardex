using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cardex.Api.Controllers;

/// <summary>The company e-mail domains whose people may sign in (administrators only — enforced in the service).</summary>
[ApiController]
[Route("api/allowed-domains")]
public class AllowedDomainsController(IAllowedDomainService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AllowedDomainDto>>> List(CancellationToken ct) =>
        Ok(await service.ListAsync(ct));

    [HttpPost]
    public async Task<ActionResult<ServiceResult>> Create(AllowedDomainInput input, CancellationToken ct) =>
        Ok(await service.CreateAsync(input, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ServiceResult>> Update(Guid id, AllowedDomainInput input, CancellationToken ct) =>
        Ok(await service.UpdateAsync(id, input, ct));
}
