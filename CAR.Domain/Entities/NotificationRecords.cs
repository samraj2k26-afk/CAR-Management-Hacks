namespace CAR.Domain.Entities;

public sealed class NotificationOutbox
{
    public Guid Id { get; set; }
    public Guid CarId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string RecipientKey { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string DeduplicationKey { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int AttemptCount { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime NextAttemptUtc { get; set; }
    public DateTime? SentUtc { get; set; }
}

public sealed class NotificationDelivery
{
    public Guid Id { get; set; }
    public Guid OutboxId { get; set; }
    public string? ProviderReference { get; set; }
    public string Result { get; set; } = string.Empty;
    public string? ErrorSummary { get; set; }
    public DateTime AttemptedUtc { get; set; }
}

public sealed class ReminderDispatch
{
    public Guid Id { get; set; }
    public Guid CarId { get; set; }
    public string ReminderType { get; set; } = string.Empty;
    public DateOnly ReminderBusinessDate { get; set; }
    public string RecipientKey { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string DeduplicationKey { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; }
}

public sealed class CarNumberCounter
{
    public string ScopeKey { get; set; } = string.Empty;
    public int CurrentYear { get; set; }
    public long LastNumber { get; set; }
    public DateTime ModifiedUtc { get; set; }
}

public sealed class SeedImportRun
{
    public Guid Id { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public DateTime StartedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public int ImportedCount { get; set; }
    public int ConflictCount { get; set; }
    public string Result { get; set; } = string.Empty;
}
