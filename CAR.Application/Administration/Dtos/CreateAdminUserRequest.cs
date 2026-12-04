namespace CAR.Application.Administration.Dtos;

public sealed class CreateAdminUserRequest
{
    public string Email { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public IReadOnlyCollection<string> Roles { get; init; } = [];
}
