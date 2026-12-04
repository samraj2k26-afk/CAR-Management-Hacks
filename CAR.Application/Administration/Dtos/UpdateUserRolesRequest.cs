namespace CAR.Application.Administration.Dtos;

public sealed class UpdateUserRolesRequest
{
    public IReadOnlyCollection<string> Roles { get; init; } = [];
}
