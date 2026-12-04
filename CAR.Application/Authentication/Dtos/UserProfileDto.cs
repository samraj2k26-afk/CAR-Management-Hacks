namespace CAR.Application.Authentication.Dtos;

public sealed class UserProfileDto
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required string DisplayName { get; init; }
    public required IReadOnlyCollection<string> Roles { get; init; }
}
