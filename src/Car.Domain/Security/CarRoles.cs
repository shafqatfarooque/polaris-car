namespace Car.Domain;

public static class CarRoles
{
    public const string Initiator = "Car.Initiator", Owner = "Car.Owner", Approver = "Car.Approver";
    public static readonly string[] All = [Initiator, Owner, Approver];
}
