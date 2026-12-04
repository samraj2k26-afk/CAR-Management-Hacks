namespace CAR.Application.Cars.Dtos;

public class CarSummaryDto
{
    public required Guid Id { get; init; }
    public required string Number { get; init; }
    public required string Title { get; init; }
    public required string Status { get; init; }
    public required string Severity { get; init; }
    public required string Plant { get; init; }
    public string? Line { get; init; }
    public required DateOnly DueDate { get; init; }
    public required string OwnerName { get; init; }
    public required string ApproverName { get; init; }
    public required bool IsOverdue { get; init; }
    public required string RowVersion { get; init; }
}
