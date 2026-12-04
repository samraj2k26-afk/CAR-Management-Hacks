namespace CAR.Application.Cars.Dtos;

public sealed class CreateCarRequest
{
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Source { get; init; } = string.Empty;
    public string Severity { get; init; } = string.Empty;
    public string Plant { get; init; } = string.Empty;
    public string? Line { get; init; }
    public string? PartNumber { get; init; }
    public DateOnly DueDate { get; init; }
    public Guid OwnerId { get; init; }
    public Guid ApproverId { get; init; }
}
