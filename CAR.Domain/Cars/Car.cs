using CAR.Domain.Users;

namespace CAR.Domain.Cars;

public sealed class Car
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Number { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public CarSource Source { get; private set; }
    public CarSeverity Severity { get; private set; }
    public string Plant { get; private set; } = string.Empty;
    public string? Line { get; private set; }
    public string? PartNumber { get; private set; }
    public DateOnly DueDate { get; private set; }
    public CarStatus Status { get; private set; } = CarStatus.Draft;
    public Guid InitiatorId { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid ApproverId { get; private set; }
    public DateTime CreatedUtc { get; private set; }
    public DateTime LastModifiedUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    public ApplicationUser? Initiator { get; private set; }
    public ApplicationUser? Owner { get; private set; }
    public ApplicationUser? Approver { get; private set; }
    public ICollection<CarAuditEntry> AuditEntries { get; private set; } = new List<CarAuditEntry>();

    private Car()
    {
    }

    public Car(
        string number,
        string title,
        string description,
        CarSource source,
        CarSeverity severity,
        string plant,
        string? line,
        string? partNumber,
        DateOnly dueDate,
        Guid initiatorId,
        Guid ownerId,
        Guid approverId,
        DateTime createdUtc)
    {
        Number = number;
        UpdateDraft(title, description, source, severity, plant, line, partNumber, dueDate, ownerId, approverId, createdUtc);
        InitiatorId = initiatorId;
        CreatedUtc = createdUtc;
        LastModifiedUtc = createdUtc;
    }

    public void UpdateDraft(
        string title,
        string description,
        CarSource source,
        CarSeverity severity,
        string plant,
        string? line,
        string? partNumber,
        DateOnly dueDate,
        Guid ownerId,
        Guid approverId,
        DateTime modifiedUtc)
    {
        Title = title.Trim();
        Description = description.Trim();
        Source = source;
        Severity = severity;
        Plant = plant.Trim();
        Line = string.IsNullOrWhiteSpace(line) ? null : line.Trim();
        PartNumber = string.IsNullOrWhiteSpace(partNumber) ? null : partNumber.Trim();
        DueDate = dueDate;
        OwnerId = ownerId;
        ApproverId = approverId;
        LastModifiedUtc = modifiedUtc;
    }

    public void Open(DateTime modifiedUtc)
    {
        Status = CarStatus.Open;
        LastModifiedUtc = modifiedUtc;
    }
}
