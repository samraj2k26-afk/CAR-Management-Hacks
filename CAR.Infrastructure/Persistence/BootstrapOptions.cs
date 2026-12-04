namespace CAR.Infrastructure.Persistence;

public sealed class BootstrapOptions
{
    public IReadOnlyCollection<BootstrapUserOptions> Users { get; init; } = [];
}

public sealed class BootstrapUserOptions
{
    public string Email { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public IReadOnlyCollection<string> Roles { get; init; } = [];
}
