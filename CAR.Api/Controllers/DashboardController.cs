using Microsoft.AspNetCore.Mvc;

namespace CAR.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController(IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApproverDashboardResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<ApproverDashboardResponse> GetDashboard()
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        return Ok(new ApproverDashboardResponse(
            Summary: new DashboardSummary(AwaitingVerification: 4, OverdueReviews: 1, Closed: 26),
            VerificationQueue:
            [
                new VerificationCarResponse("CAR-2026-0021", "Weld porosity", "High", "Verification", new DateOnly(2026, 2, 3)),
                new VerificationCarResponse("CAR-2026-0018", "Weld undercut", "Medium", "Verification", new DateOnly(2026, 2, 6)),
                new VerificationCarResponse("CAR-2026-0016", "Painting coverage out of spec", "Low", "Verification", new DateOnly(2026, 2, 9)),
            ],
            IsPreview: true));
    }
}

public sealed record ApproverDashboardResponse(
    DashboardSummary Summary,
    IReadOnlyList<VerificationCarResponse> VerificationQueue,
    bool IsPreview);

public sealed record DashboardSummary(int AwaitingVerification, int OverdueReviews, int Closed);

public sealed record VerificationCarResponse(
    string Id,
    string IssueTitle,
    string Priority,
    string Status,
    DateOnly DueDate);
