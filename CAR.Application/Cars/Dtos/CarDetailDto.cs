namespace CAR.Application.Cars.Dtos;

public sealed class CarDetailDto : CarSummaryDto
{
    public required string Description { get; init; }
    public required string Source { get; init; }
    public required Guid InitiatorId { get; init; }
    public required string InitiatorName { get; init; }
    public required Guid OwnerId { get; init; }
    public required Guid ApproverId { get; init; }
    public required IReadOnlyCollection<CarHistoryDto> History { get; init; }
    public required bool CanEditDraft { get; init; }
    public required bool CanOpen { get; init; }
}
