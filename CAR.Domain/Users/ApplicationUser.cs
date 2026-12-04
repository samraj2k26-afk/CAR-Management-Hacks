namespace CAR.Domain.Users;

public sealed class ApplicationUser
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
    public ICollection<UserRoleAssignment> RoleAssignments { get; private set; } = new List<UserRoleAssignment>();

    private ApplicationUser()
    {
    }

    public ApplicationUser(string email, string displayName, string passwordHash)
    {
        Email = email;
        DisplayName = displayName;
        PasswordHash = passwordHash;
    }
}
