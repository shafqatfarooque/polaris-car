namespace Car.Domain;

public sealed record Actor(string Id, IReadOnlyCollection<string> Roles)
{
    public bool Approves => Roles.Contains(CarRoles.Approver);
    public bool Owns => Approves || Roles.Contains(CarRoles.Owner);
    public bool Initiates => Roles.Contains(CarRoles.Initiator);
    public bool HasRole => Initiates || Owns;
}
