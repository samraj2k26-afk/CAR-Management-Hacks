namespace CAR.Application.Cars.Dtos;

public sealed class CarQuery
{
    public string? Search { get; init; }
    public string? Status { get; init; }
    public string? Severity { get; init; }
    public string? Plant { get; init; }
    public bool? OverdueOnly { get; init; }
}
