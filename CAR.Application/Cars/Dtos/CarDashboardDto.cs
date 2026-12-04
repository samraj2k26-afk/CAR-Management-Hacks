namespace CAR.Application.Cars.Dtos;

public sealed class CarDashboardDto
{
    public required IReadOnlyCollection<MetricCountDto> ByStatus { get; init; }
    public required IReadOnlyCollection<MetricCountDto> BySeverity { get; init; }
    public required int OverdueCount { get; init; }
    public required int OpenCount { get; init; }
}
