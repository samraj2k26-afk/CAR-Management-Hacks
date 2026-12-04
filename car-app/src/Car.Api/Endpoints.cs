using Car.Api.Data;
using Car.Api.Services;
using Car.Domain;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;

namespace Car.Api;

public sealed class ReadyCheck(CarDb db, IAttachmentStore store) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        if (!await db.Database.CanConnectAsync(ct)) return HealthCheckResult.Unhealthy("database unreachable");
        return store.IsReachable() ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("attachment store unreachable");
    }
}

public static class Endpoints
{
    public static void Map(WebApplication app)
    {
        // Public endpoints live OUTSIDE /api/*.
        app.MapPost("/auth/login", async (LoginRequest r, AuthService auth, CancellationToken ct) => Results.Ok(await auth.LoginAsync(r, ct))).AllowAnonymous();
        app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();
        app.MapOpenApi();                            // /openapi/v1.json, protected by the fallback policy: not anonymous

        // Every /api/v1 endpoint requires a signed-in user holding at least Car.Initiator (no role => 403).
        var api = app.MapGroup("/api/v1").RequireAuthorization("Initiator");

        api.MapGet("/me", (HttpContext http) =>
        {
            var c = Caller.From(http.User);
            return Results.Ok(new { id = c.Id, displayName = c.Name, effectiveRole = c.Role.ToString() });
        });
        api.MapGet("/people", async (CarService s, CancellationToken ct) => Results.Ok(await s.PeopleAsync(ct)));

        api.MapGet("/dashboard", async (CarService s, CancellationToken ct) => Results.Ok(await s.DashboardAsync(ct)));
        api.MapGet("/cars", async (CarService s, CancellationToken ct, CarStatus? status, Severity? severity, string? plant, Guid? ownerId,
            bool? overdue, string? q, string? sort, int page = 1, int pageSize = 20) =>
            Results.Ok(await s.ListAsync(status, severity, plant, ownerId, overdue, q, sort, page, pageSize, ct)));
        api.MapGet("/cars/{id:guid}", async (Guid id, HttpContext h, CarService s, CancellationToken ct) =>
            Results.Ok(await s.GetAsync(Caller.From(h.User), id, ct)));

        api.MapPost("/cars", async (CreateCarRequest r, HttpContext h, CarService s, CancellationToken ct) =>
        {
            var created = await s.CreateAsync(Caller.From(h.User), r, ct);
            return Results.Created($"/api/v1/cars/{created.Id}", created);
        });
        api.MapPut("/cars/{id:guid}", async (Guid id, UpdateCarRequest r, HttpContext h, CarService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateAsync(Caller.From(h.User), id, r, ct)));
        api.MapPost("/cars/{id:guid}/transitions", async (Guid id, TransitionRequest r, HttpContext h, CarService s, CancellationToken ct) =>
            Results.Ok(await s.TransitionAsync(Caller.From(h.User), id, r, ct)));
        api.MapPut("/cars/{id:guid}/owner", async (Guid id, ReassignRequest r, HttpContext h, CarService s, CancellationToken ct) =>
            Results.Ok(await s.ReassignAsync(Caller.From(h.User), id, r, ct))).RequireAuthorization("Approver");
        api.MapPost("/cars/{id:guid}/comments", async (Guid id, CommentRequest r, HttpContext h, CarService s, CancellationToken ct) =>
            Results.Ok(await s.CommentAsync(Caller.From(h.User), id, r.Comment, ct)));

        api.MapPost("/cars/{id:guid}/attachments", async (Guid id, IFormFile file, HttpContext h, CarService s, CancellationToken ct) =>
        {
            await using var stream = file.OpenReadStream();
            return Results.Ok(await s.AddAttachmentAsync(Caller.From(h.User), id, file.FileName, file.Length, stream, ct));
        }).DisableAntiforgery(); // bearer-token API: no cookies, so no CSRF surface
        api.MapGet("/cars/{id:guid}/attachments/{attId:guid}", async (Guid id, Guid attId, HttpContext h, CarService s, CancellationToken ct) =>
        {
            var (stream, name, type) = await s.OpenAttachmentAsync(Caller.From(h.User), id, attId, ct);
            h.Response.Headers["X-Content-Type-Options"] = "nosniff";
            return Results.File(stream, type, name); // Content-Disposition: attachment
        });
        api.MapDelete("/cars/{id:guid}/attachments/{attId:guid}", async (Guid id, Guid attId, HttpContext h, CarService s, CancellationToken ct) =>
            Results.Ok(await s.RemoveAttachmentAsync(Caller.From(h.User), id, attId, ct)));

        // Demo helper (non-production only): run the reminder job now instead of waiting for 07:00.
        if (!app.Environment.IsProduction())
            api.MapPost("/admin/run-reminders", async (ReminderService r, CancellationToken ct) => Results.Ok(new { created = await r.RunAsync(ct) }))
                .RequireAuthorization("Approver");

        api.Map("/{**rest}", () => Results.NotFound());   // unknown /api paths never fall through to the SPA

        app.MapFallbackToFile("index.html").AllowAnonymous();   // Angular client-side routes
    }
}
