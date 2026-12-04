namespace CAR.Domain.Cars;

public sealed class CarAuditEntry
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid CarId { get; private set; }
    public string ActionType { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string? ChangedByUserId { get; private set; }
    public DateTime ChangedUtc { get; private set; }
    public string? FromStatus { get; private set; }
    public string? ToStatus { get; private set; }
    public string? ChangeSetJson { get; private set; }
    public Car? Car { get; private set; }

    private CarAuditEntry()
    {
    }

    public CarAuditEntry(
        Guid carId,
        string actionType,
        string description,
        string changedByUserId,
        DateTime changedUtc,
        string? fromStatus = null,
        string? toStatus = null,
        string? changeSetJson = null)
    {
        CarId = carId;
        ActionType = actionType;
        Description = description;
        ChangedByUserId = changedByUserId;
        ChangedUtc = changedUtc;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangeSetJson = changeSetJson;
    }
}
