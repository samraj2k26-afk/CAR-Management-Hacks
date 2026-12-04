namespace CAR.Application.Administration.Dtos;

public sealed class AdminUserSummaryDto
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required string DisplayName { get; init; }
    public required bool IsActive { get; init; }
    public required IReadOnlyCollection<string> Roles { get; init; }
}
