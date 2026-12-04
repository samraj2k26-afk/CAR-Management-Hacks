namespace CAR.Application.Authentication.Dtos;

public sealed class LoginResponse
{
    public required string AccessToken { get; init; }
    public required UserProfileDto User { get; init; }
}
