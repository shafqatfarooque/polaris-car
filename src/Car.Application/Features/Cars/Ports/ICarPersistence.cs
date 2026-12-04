using Car.Domain;
namespace Car.Application.Features.Cars.Ports;
// Stages changes on the same request-scoped unit of work. The caller retains commit ownership.
public interface ICarPersistence
{
    Task<CorrectiveAction?> FindAsync(Guid id, CancellationToken ct);
    void SetOriginalVersion(CorrectiveAction car, byte[] version);
    void AddAudit(AuditEntry entry);
    Task<bool> HasNotificationAsync(string dedupKey, CancellationToken ct);
    void AddNotification(PendingNotification notification);
}
