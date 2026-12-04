namespace CAR.Domain.Entities;

public sealed class CarAudit
{
    public Guid Id { get; set; }
    public Guid CarId { get; set; }
    public Guid? ActorUserId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? FromStatus { get; set; }
    public string? ToStatus { get; set; }
    public string ChangeSummary { get; set; } = string.Empty;
    public string? CorrelationId { get; set; }
    public DateTime OccurredUtc { get; set; }
}
