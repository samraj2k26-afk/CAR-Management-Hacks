using CAR.Domain.Users;

namespace CAR.Application.Common.Constants;

public static class RoleNames
{
    public const string Initiator = "Car.Initiator";
    public const string Owner = "Car.Owner";
    public const string Approver = "Car.Approver";
    public const string Admin = "Car.Admin";

    public static readonly IReadOnlyCollection<string> All = [Initiator, Owner, Approver, Admin];

    public static string ToRoleName(CarRole role)
    {
        return role switch
        {
            CarRole.Initiator => Initiator,
            CarRole.Owner => Owner,
            CarRole.Approver => Approver,
            CarRole.Admin => Admin,
            _ => throw new InvalidOperationException("Unknown role."),
        };
    }

    public static bool TryParse(string roleName, out CarRole role)
    {
        role = roleName.Trim() switch
        {
            Initiator => CarRole.Initiator,
            Owner => CarRole.Owner,
            Approver => CarRole.Approver,
            Admin => CarRole.Admin,
            _ => default,
        };

        return roleName.Trim() is Initiator or Owner or Approver or Admin;
    }

    public static bool HasAnyCarRole(IEnumerable<string> roles)
    {
        return roles.Any(role => role is Initiator or Owner or Approver);
    }
}
