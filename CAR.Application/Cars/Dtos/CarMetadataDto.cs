namespace CAR.Application.Cars.Dtos;

public sealed class CarMetadataDto
{
    public required IReadOnlyCollection<string> Statuses { get; init; }
    public required IReadOnlyCollection<string> Severities { get; init; }
    public required IReadOnlyCollection<string> Sources { get; init; }
    public required DateOnly MinimumDueDate { get; init; }
}
