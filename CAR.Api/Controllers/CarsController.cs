using CAR.Application.Cars.Dtos;
using CAR.Application.Cars.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CAR.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/cars")]
public sealed class CarsController : ControllerBase
{
    private readonly CarService _carService;

    public CarsController(CarService carService)
    {
        _carService = carService;
    }

    [HttpGet]
    [ProducesResponseType<CarListResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CarListResponse>> GetList([FromQuery] CarQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _carService.GetListAsync(query, cancellationToken));
    }

    [HttpGet("dashboard")]
    [ProducesResponseType<CarDashboardDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CarDashboardDto>> GetDashboard(CancellationToken cancellationToken)
    {
        return Ok(await _carService.GetDashboardAsync(cancellationToken));
    }

    [HttpGet("assignable-users")]
    [ProducesResponseType<IReadOnlyCollection<CarLookupDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<CarLookupDto>>> GetAssignableUsers(CancellationToken cancellationToken)
    {
        return Ok(await _carService.GetAssignableUsersAsync(cancellationToken));
    }

    [HttpGet("metadata")]
    [ProducesResponseType<CarMetadataDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CarMetadataDto>> GetMetadata(CancellationToken cancellationToken)
    {
        return Ok(await _carService.GetMetadataAsync(cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CarDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CarDetailDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _carService.GetByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<CarDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CarDetailDto>> Create([FromBody] CreateCarRequest request, CancellationToken cancellationToken)
    {
        var response = await _carService.CreateDraftAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}/draft")]
    [ProducesResponseType<CarDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CarDetailDto>> UpdateDraft(Guid id, [FromBody] UpdateDraftCarRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _carService.UpdateDraftAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:guid}/open")]
    [ProducesResponseType<CarDetailDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CarDetailDto>> Open(Guid id, [FromBody] OpenCarRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _carService.OpenAsync(id, request, cancellationToken));
    }
}
