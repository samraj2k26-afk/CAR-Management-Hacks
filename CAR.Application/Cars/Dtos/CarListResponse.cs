namespace CAR.Application.Cars.Dtos;

public sealed class CarListResponse
{
    public required IReadOnlyCollection<CarSummaryDto> Items { get; init; }
    public required int TotalCount { get; init; }
}
