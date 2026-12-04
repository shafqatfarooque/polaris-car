namespace Car.Application.Features.Cars.Ports;

public sealed record PendingNotification(Guid CarId, string Channel, string Recipient, string PayloadJson, string DedupKey, DateTimeOffset CreatedAtUtc, DateTimeOffset NextAttemptAtUtc, string EventId = "", string EventType = "");
