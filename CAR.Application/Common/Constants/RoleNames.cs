namespace CAR.Application.Common.Constants;

public static class RoleNames
{
    public const string Initiator = "Car.Initiator";
    public const string Owner = "Car.Owner";
    public const string Approver = "Car.Approver";

    public static readonly IReadOnlyCollection<string> All = [Initiator, Owner, Approver];
}
