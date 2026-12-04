using Car.Application.Features.Cars.Ports;
using Car.Domain;
using Microsoft.EntityFrameworkCore;
namespace Car.Infrastructure.Persistence;

public sealed class EfCarPersistence(Car.Api.Infrastructure.Persistence.CarDb db) : ICarPersistence
{
    public Task<CorrectiveAction?> FindAsync(Guid id, CancellationToken ct) => db.Cars.SingleOrDefaultAsync(c => c.Id == id, ct);
    public void SetOriginalVersion(CorrectiveAction car, byte[] version) => db.Entry(car).Property(c => c.RowVersion).OriginalValue = version;
    public void AddAudit(AuditEntry e) => db.History.Add(new() { CarId = e.CarId, ActorId = e.ActorId, Action = e.Action, FieldName = e.FieldName, FromStatus = e.FromStatus, ToStatus = e.ToStatus, OldValue = e.OldValue, NewValue = e.NewValue, Comment = e.Comment, ChangeSetId = e.ChangeSetId, OccurredAtUtc = e.OccurredAtUtc });
    public async Task<bool> HasNotificationAsync(string key, CancellationToken ct) => await db.Outbox.AnyAsync(x => x.DedupKey == key, ct) || db.Outbox.Local.Any(x => x.DedupKey == key);
    public void AddNotification(PendingNotification n) => db.Outbox.Add(new() { CarId = n.CarId, EventId = n.EventId, EventType = n.EventType, Channel = n.Channel, Recipient = n.Recipient, PayloadJson = n.PayloadJson, DedupKey = n.DedupKey, CreatedAtUtc = n.CreatedAtUtc, NextAttemptAtUtc = n.NextAttemptAtUtc });
}
