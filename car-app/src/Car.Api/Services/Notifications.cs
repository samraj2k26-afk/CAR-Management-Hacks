using Car.Api.Data;
using Car.Domain;
using Microsoft.EntityFrameworkCore;

namespace Car.Api.Services;

public interface IEmailSender { Task SendAsync(string to, string subject, string body, CancellationToken ct); }
public interface ITeamsNotifier { Task PostAsync(string title, string body, CancellationToken ct); }

/// <summary>
/// Default local senders only write to the log. Swap in Azure Communication Services / Microsoft 365 Agents SDK
/// implementations of the same interfaces when the approved resources are provisioned.
/// </summary>
public sealed class LogEmailSender(ILogger<LogEmailSender> log) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct)
    {
        log.LogInformation("[DEV EMAIL] to={To} subject={Subject}\n{Body}", to, subject, body);
        return Task.CompletedTask;
    }
}

public sealed class LogTeamsNotifier(ILogger<LogTeamsNotifier> log) : ITeamsNotifier
{
    public Task PostAsync(string title, string body, CancellationToken ct)
    {
        log.LogInformation("[DEV TEAMS CARD] {Title}\n{Body}", title, body);
        return Task.CompletedTask;
    }
}

/// <summary>Adds outbox rows to the current DbContext so they commit in the same transaction as the business change.</summary>
public sealed class OutboxWriter(CarDb db, PlantClock clock, IConfiguration cfg)
{
    string BaseUrl => cfg["Notifications:BaseUrl"] ?? "https://localhost:7001";

    public void Enqueue(CarRecord car, NotificationEvent evt, string whatChanged, string keySuffix)
    {
        foreach (var n in NotificationRules.ForEvent(evt, car))
            db.Outbox.Add(Make(car, n, whatChanged, keySuffix));
    }

    /// <summary>For reminders: skips rows whose dedup key already exists. Returns how many were added.</summary>
    public async Task<int> EnqueueIfNewAsync(CarRecord car, NotificationEvent evt, string whatChanged, string keySuffix, CancellationToken ct)
    {
        var added = 0;
        foreach (var n in NotificationRules.ForEvent(evt, car))
        {
            var row = Make(car, n, whatChanged, keySuffix);
            if (db.Outbox.Local.Any(o => o.DedupKey == row.DedupKey) || await db.Outbox.AnyAsync(o => o.DedupKey == row.DedupKey, ct)) continue;
            db.Outbox.Add(row);
            added++;
        }
        return added;
    }

    public async Task<bool> EnqueueDigestAsync(string subject, string body, string dateKey, CancellationToken ct)
    {
        var key = $"{NotificationEvent.OverdueDigest}:{dateKey}";
        if (await db.Outbox.AnyAsync(o => o.DedupKey == key, ct)) return false;
        db.Outbox.Add(new OutboxMessage
        {
            Id = Guid.CreateVersion7(), Channel = nameof(NotificationChannel.Teams), Event = nameof(NotificationEvent.OverdueDigest),
            Subject = subject, Body = body, DedupKey = key, NextAttemptAt = clock.UtcNow, CreatedAt = clock.UtcNow
        });
        return true;
    }

    OutboxMessage Make(CarRecord car, PlannedNotification n, string what, string keySuffix)
    {
        var (subject, body) = NotificationContent.Build(n.Event, car, what, BaseUrl);
        return new OutboxMessage
        {
            Id = Guid.CreateVersion7(), Channel = n.Channel.ToString(), Event = n.Event.ToString(), CarId = car.Id,
            RecipientUserId = n.RecipientId, Subject = subject, Body = body,
            DedupKey = $"{n.Event}:{car.Id}:{n.Channel}:{n.RecipientId?.ToString() ?? "channel"}:{keySuffix}",
            NextAttemptAt = clock.UtcNow, CreatedAt = clock.UtcNow
        };
    }
}

/// <summary>FR-45: sends due rows, retries with back-off, never touches the user's request.</summary>
public sealed class OutboxProcessor(CarDb db, IEmailSender email, ITeamsNotifier teams, PlantClock clock,
    IHostEnvironment env, IConfiguration cfg, ILogger<OutboxProcessor> log)
{
    public const int MaxAttempts = 8;

    public async Task<int> ProcessOnceAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var due = await db.Outbox.Where(o => o.SentAt == null && o.Attempts < MaxAttempts && o.NextAttemptAt <= now)
            .OrderBy(o => o.NextAttemptAt).Take(20).ToListAsync(ct);
        var sent = 0;
        foreach (var m in due)
        {
            try
            {
                if (m.Channel == nameof(NotificationChannel.Email))
                {
                    var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == m.RecipientUserId, ct)
                               ?? throw new InvalidOperationException("Recipient not found.");
                    var to = RecipientPolicy.Resolve(user.Email, env.IsProduction(), cfg["Notifications:RedirectEmail"]);
                    await email.SendAsync(to, m.Subject, m.Body, ct);
                }
                else await teams.PostAsync(m.Subject, m.Body, ct);
                m.SentAt = clock.UtcNow;
                m.LastError = null;
                sent++;
            }
            catch (Exception ex)
            {
                m.Attempts++;
                m.LastError = ex.GetType().Name;
                m.NextAttemptAt = clock.UtcNow.AddSeconds(Math.Min(3600, 10 * Math.Pow(2, m.Attempts)));
                if (m.Attempts >= MaxAttempts) log.LogError("Outbox message {Id} ({Event}) exhausted its retries: {Error}", m.Id, m.Event, ex.GetType().Name);
                else log.LogWarning("Outbox message {Id} failed (attempt {Attempt}): {Error}", m.Id, m.Attempts, ex.GetType().Name);
            }
        }
        if (due.Count > 0) await db.SaveChangesAsync(ct);
        return sent;
    }
}

public sealed class ReminderService(CarDb db, OutboxWriter outbox, PlantClock clock)
{
    /// <summary>Idempotent: dedup keys guarantee one logical notification per CAR, recipient and day (due-soon: once per CAR).</summary>
    public async Task<int> RunAsync(CancellationToken ct)
    {
        var today = clock.Today;
        var soonLimit = today.AddDays(3);
        var active = new[] { CarStatus.Open, CarStatus.Containment, CarStatus.RootCauseAnalysis, CarStatus.CorrectiveAction, CarStatus.Verification };
        var cars = await db.Cars.Where(c => active.Contains(c.Status) && c.DueDate != null && c.DueDate <= soonLimit).ToListAsync(ct);
        var created = 0;
        var overdue = new List<CarRecord>();
        foreach (var c in cars)
        {
            if (c.DueDate < today)
            {
                overdue.Add(c);
                created += await outbox.EnqueueIfNewAsync(c, NotificationEvent.Overdue, $"Overdue since {c.DueDate:yyyy-MM-dd}", today.ToString("yyyy-MM-dd"), ct);
            }
            else if (c.DueDate > today)
                created += await outbox.EnqueueIfNewAsync(c, NotificationEvent.DueSoon, $"Due on {c.DueDate:yyyy-MM-dd}", "once", ct);
        }
        if (overdue.Count > 0)
        {
            var lines = overdue.OrderBy(c => c.DueDate).Select(c => $"{c.Number} | {c.Title} | {c.Severity} | {c.Status} | due {c.DueDate:yyyy-MM-dd}");
            if (await outbox.EnqueueDigestAsync($"Overdue CARs ({overdue.Count})", string.Join("\n", lines), today.ToString("yyyy-MM-dd"), ct)) created++;
        }
        if (created > 0) await db.SaveChangesAsync(ct);
        return created;
    }
}

public sealed class OutboxDispatcher(IServiceScopeFactory scopes, ILogger<OutboxDispatcher> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<OutboxProcessor>().ProcessOnceAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning("Outbox dispatcher cycle failed: {Error}", ex.GetType().Name); }
        } while (await timer.WaitForNextTickAsync(ct));
    }
}

public sealed class ReminderJob(IServiceScopeFactory scopes, ILogger<ReminderJob> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var clock = scope.ServiceProvider.GetRequiredService<PlantClock>();
                if (clock.LocalNow.Hour >= clock.ReminderHour)
                    await scope.ServiceProvider.GetRequiredService<ReminderService>().RunAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning("Reminder job failed: {Error}", ex.GetType().Name); }
        } while (await timer.WaitForNextTickAsync(ct));
    }
}
