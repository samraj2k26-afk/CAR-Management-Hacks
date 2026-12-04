using CAR.Application.Contracts;
using CAR.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CAR.Api.Controllers;

[ApiController]
[Authorize(Roles = "Car.Initiator,Car.Owner,Car.Approver")]
[Route("api/dashboard")]
public sealed class DashboardController(CarService carService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(DashboardSummary), StatusCodes.Status200OK)]
    public Task<DashboardSummary> Get(CancellationToken cancellationToken) =>
        carService.GetDashboardAsync(cancellationToken);
}
