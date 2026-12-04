using CAR.Application.Contracts;
using CAR.Application.Exceptions;
using CAR.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CAR.Api.Controllers;

[ApiController]
[Authorize(Roles = "Car.Initiator,Car.Owner,Car.Approver")]
[Route("api/reference")]
public sealed class ReferenceController(CarService carService) : ControllerBase
{
    [HttpGet("{type}")]
    [ProducesResponseType(typeof(IReadOnlyList<ReferenceItem>), StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<ReferenceItem>> Get(
        string type,
        [FromQuery] Guid? plantId,
        CancellationToken cancellationToken)
    {
        var references = await carService.GetReferencesAsync(plantId, cancellationToken);
        return type.ToLowerInvariant() switch
        {
            "plants" => references.Plants,
            "lines" or "productionlines" => references.ProductionLines,
            "sources" => references.Sources,
            "severities" => references.Severities,
            _ => throw CarOperationException.BadRequest("Reference type must be plants, lines, sources, or severities.")
        };
    }
}
