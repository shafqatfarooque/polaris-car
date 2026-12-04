namespace Car.Domain;

public sealed record RuleResult(bool Allowed, int Status, string Reason)
{
    public static RuleResult Yes => new(true, 200, "");
    public static RuleResult Deny(string reason) => new(false, 403, reason);
    public static RuleResult Invalid(string reason) => new(false, 409, reason);
}
