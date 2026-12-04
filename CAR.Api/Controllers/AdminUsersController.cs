using CAR.Application.Administration.Dtos;
using CAR.Application.Administration.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CAR.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/users")]
public sealed class AdminUsersController : ControllerBase
{
    private readonly AdminUserService _adminUserService;

    public AdminUsersController(AdminUserService adminUserService)
    {
        _adminUserService = adminUserService;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyCollection<AdminUserSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<AdminUserSummaryDto>>> GetUsers(CancellationToken cancellationToken)
    {
        return Ok(await _adminUserService.GetUsersAsync(cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<AdminUserSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminUserSummaryDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _adminUserService.GetByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<AdminUserSummaryDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AdminUserSummaryDto>> Create([FromBody] CreateAdminUserRequest request, CancellationToken cancellationToken)
    {
        var response = await _adminUserService.CreateUserAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}/roles")]
    [ProducesResponseType<AdminUserSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminUserSummaryDto>> UpdateRoles(Guid id, [FromBody] UpdateUserRolesRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _adminUserService.UpdateRolesAsync(id, request, cancellationToken));
    }

    [HttpPut("{id:guid}/status")]
    [ProducesResponseType<AdminUserSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminUserSummaryDto>> UpdateStatus(Guid id, [FromBody] UpdateUserStatusRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _adminUserService.UpdateStatusAsync(id, request, cancellationToken));
    }
}
