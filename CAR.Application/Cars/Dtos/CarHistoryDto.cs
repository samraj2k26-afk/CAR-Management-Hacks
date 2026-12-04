namespace CAR.Application.Cars.Dtos;

public sealed class CarHistoryDto
{
    public required Guid Id { get; init; }
    public required string ActionType { get; init; }
    public required string Description { get; init; }
    public required string ChangedBy { get; init; }
    public required DateTime ChangedUtc { get; init; }
    public string? FromStatus { get; init; }
    public string? ToStatus { get; init; }
}
