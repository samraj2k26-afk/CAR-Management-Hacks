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
        UpdateIdentity(email, displayName);
        SetPasswordHash(passwordHash);
    }

    public void UpdateIdentity(string email, string displayName)
    {
        Email = NormalizeRequired(email, nameof(email));
        DisplayName = NormalizeRequired(displayName, nameof(displayName));
    }

    public void SetPasswordHash(string passwordHash)
    {
        PasswordHash = NormalizeRequired(passwordHash, nameof(passwordHash));
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
    }

    public void ReplaceRoles(IEnumerable<CarRole> roles)
    {
        ArgumentNullException.ThrowIfNull(roles);

        var distinctRoles = roles.Distinct().ToArray();
        RoleAssignments.Clear();

        foreach (var role in distinctRoles)
        {
            RoleAssignments.Add(new UserRoleAssignment(Id, role));
        }
    }

    private static string NormalizeRequired(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", paramName);
        }

        return value.Trim();
    }
}
