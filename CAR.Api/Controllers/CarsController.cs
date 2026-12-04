using System.ComponentModel.DataAnnotations;
using CAR.Application.Contracts;
using CAR.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CAR.Api.Controllers;

[ApiController]
[Authorize(Roles = "Car.Initiator,Car.Owner,Car.Approver")]
[Route("api/cars")]
public sealed class CarsController(CarService carService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<CarListItem>), StatusCodes.Status200OK)]
    public Task<PagedResult<CarListItem>> Search(
        [FromQuery] string? status,
        [FromQuery] int? severityId,
        [FromQuery] Guid? plantId,
        [FromQuery] Guid? ownerUserId,
        [FromQuery] bool? overdue,
        [FromQuery] string? search,
        [FromQuery] string? sortBy,
        [FromQuery] bool descending = false,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        carService.SearchAsync(
            new CarListQuery(
                status,
                severityId,
                plantId,
                ownerUserId,
                overdue,
                search,
                sortBy,
                descending,
                page,
                pageSize),
            cancellationToken);

    [HttpPost]
    [Authorize(Roles = "Car.Initiator")]
    [ProducesResponseType(typeof(CarDetails), StatusCodes.Status201Created)]
    public async Task<ActionResult<CarDetails>> Create(
        [FromBody] CreateCarRequest request,
        CancellationToken cancellationToken)
    {
        var car = await carService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = car.Id }, car);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CarDetails), StatusCodes.Status200OK)]
    public Task<CarDetails> Get(Guid id, CancellationToken cancellationToken) =>
        carService.GetAsync(id, cancellationToken);

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Car.Initiator")]
    [ProducesResponseType(typeof(CarDetails), StatusCodes.Status200OK)]
    public Task<CarDetails> UpdateDraft(
        Guid id,
        [FromBody] UpdateCarRequest request,
        CancellationToken cancellationToken) =>
        carService.UpdateDraftAsync(id, request, cancellationToken);

    [HttpPost("{id:guid}/transitions")]
    [ProducesResponseType(typeof(CarDetails), StatusCodes.Status200OK)]
    public Task<CarDetails> Transition(
        Guid id,
        [FromBody] TransitionCarRequest request,
        CancellationToken cancellationToken) =>
        carService.TransitionAsync(id, request, cancellationToken);

    [HttpPost("{id:guid}/reassign-owner")]
    [Authorize(Roles = "Car.Approver")]
    [ProducesResponseType(typeof(CarDetails), StatusCodes.Status200OK)]
    public Task<CarDetails> ReassignOwner(
        Guid id,
        [FromBody] ReassignOwnerRequest request,
        CancellationToken cancellationToken) =>
        carService.ReassignOwnerAsync(id, request, cancellationToken);

    [HttpGet("{id:guid}/history")]
    [ProducesResponseType(typeof(IReadOnlyList<CarAuditItem>), StatusCodes.Status200OK)]
    public Task<IReadOnlyList<CarAuditItem>> History(Guid id, CancellationToken cancellationToken) =>
        carService.GetHistoryAsync(id, cancellationToken);
}
