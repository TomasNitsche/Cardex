using Cardex.Application.DTOs;
using Cardex.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace Cardex.Api.Controllers;

/// <summary>User and role administration (administrators only — enforced in the service).</summary>
[ApiController]
[Route("api/users")]
public class UsersController(IUserAdminService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserAdminDto>>> List(CancellationToken ct) =>
        Ok(await service.ListAsync(ct));

    [HttpPost]
    public async Task<ActionResult<ServiceResult>> Create(UserAdminInput input, CancellationToken ct) =>
        Ok(await service.CreateAsync(input, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ServiceResult>> Update(Guid id, UserAdminInput input, CancellationToken ct) =>
        Ok(await service.UpdateAsync(id, input, ct));

    [HttpPost("{id:guid}/unlink-microsoft")]
    public async Task<ActionResult<ServiceResult>> UnlinkMicrosoft(Guid id, CancellationToken ct) =>
        Ok(await service.UnlinkMicrosoftAsync(id, ct));
}
