namespace CAR.Domain.Users;

public sealed class UserRoleAssignment
{
    public Guid UserId { get; private set; }
    public CarRole Role { get; private set; }
    public ApplicationUser? User { get; private set; }

    private UserRoleAssignment()
    {
    }

    public UserRoleAssignment(Guid userId, CarRole role)
    {
        UserId = userId;
        Role = role;
    }
}
