namespace Car.Application.Features.Cars.Ports;

public sealed record AuditEntry(Guid CarId, string ActorId, string Action, string? OldValue, string NewValue, string? Comment, Guid ChangeSetId, DateTimeOffset OccurredAtUtc, string FieldName = "Snapshot", string? FromStatus = null, string? ToStatus = null);
