namespace Car.Domain;

public sealed record NotificationTarget(string Channel, string Recipient);
// Recipients are user IDs, never addresses supplied by the browser.
public static class NotificationRules
{
    public static NotificationTarget[] ForEvent(CorrectiveAction car, string eventName)
    {
        var emails = eventName switch
        {
            "Opened" => new[] { car.OwnerId, car.ApproverId },
            "Verification" => [car.ApproverId],
            "Rejected" => [car.OwnerId],
            "Closed" or "Cancelled" => [car.InitiatorId, car.OwnerId],
            "Reassigned" => [car.OwnerId],
            "DueSoon" => [car.OwnerId],
            "Overdue" => car.Severity is Severity.High or Severity.Critical ? [car.OwnerId, car.ApproverId] : [car.OwnerId],
            _ => Array.Empty<string?>()
        };
        var targets = emails.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().Select(id => new NotificationTarget("Email", id!)).ToList();
        if (eventName is "Opened" or "Closed" or "Cancelled")
            targets.Add(new("Teams", "test-channel"));
        return targets.ToArray();
    }
    public static string? Event(CarStatus before, CarStatus after) => (before, after) switch
    {
        (CarStatus.Draft, CarStatus.Open) => "Opened",
        (_, CarStatus.Verification) => "Verification",
        (CarStatus.Verification, CarStatus.CorrectiveAction) => "Rejected",
        (_, CarStatus.Closed) => "Closed",
        (_, CarStatus.Cancelled) => "Cancelled",
        _ => null
    };
}
public sealed record NotificationPayload(string Number, string Title, string Severity, string Status, string? DueDate, string Changed, string Link);
public static class NotificationSafety
{
    public static string TestDestination(string? testDestination) => string.IsNullOrWhiteSpace(testDestination)
        ? throw new InvalidOperationException("Configure an approved test destination before sending.") : testDestination;
}
