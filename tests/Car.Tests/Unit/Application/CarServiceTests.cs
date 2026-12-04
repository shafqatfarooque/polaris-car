using Car.Application.Features.Cars;
using Car.Application.Features.Cars.Ports;
using Car.Domain;
using Xunit;
namespace Car.Tests.Unit.Application;

public class CarServiceTests
{
    private sealed class Persistence : ICarPersistence
    {
        public CorrectiveAction? Car
        {
            get; set;
        }
        public byte[]? OriginalVersion; public List<AuditEntry> Audit = []; public List<PendingNotification> Pending = [];
        public Task<CorrectiveAction?> FindAsync(Guid id, CancellationToken ct) => Task.FromResult(Car?.Id == id ? Car : null);
        public void SetOriginalVersion(CorrectiveAction car, byte[] version) => OriginalVersion = version;
        public void AddAudit(AuditEntry entry) => Audit.Add(entry);
        public Task<bool> HasNotificationAsync(string key, CancellationToken ct) => Task.FromResult(Pending.Any(p => p.DedupKey == key));
        public void AddNotification(PendingNotification notification) => Pending.Add(notification);
    }
    private sealed class Roles : IRoleDirectory
    {
        public Task<IReadOnlyCollection<string>?> RolesForAsync(string id) => Task.FromResult<IReadOnlyCollection<string>?>(id == "owner" ? [CarRoles.Owner] : id == "approver" ? [CarRoles.Approver] : null);
    }
    private static CarService Service(Persistence persistence) => new(persistence, new Roles(), TimeProvider.System, new CarServiceOptions("Asia/Kolkata", "https://localhost:7443"));
    [Fact]
    public async Task Missing_record_preserves_404()
    {
        var error = await Assert.ThrowsAsync<ApiFault>(() => Service(new()).Load(Guid.NewGuid()));
        Assert.Equal(404, error.Status);
    }
    [Fact]
    public void Matching_version_is_staged_for_concurrency_check()
    {
        var p = new Persistence();
        var car = new CorrectiveAction { RowVersion = [1, 2, 3] };
        Service(p).Version(car, Convert.ToBase64String(car.RowVersion));
        Assert.Equal(car.RowVersion, p.OriginalVersion);
    }
    [Fact]
    public void Stale_version_never_stages_a_write()
    {
        var p = new Persistence();
        Assert.Equal(409, Assert.Throws<ApiFault>(() => Service(p).Version(new() { RowVersion = [1] }, Convert.ToBase64String([2]))).Status);
        Assert.Null(p.OriginalVersion);
    }
    [Fact]
    public void Audit_preserves_actor_before_and_after_without_committing()
    {
        var p = new Persistence();
        var car = new CorrectiveAction { Title = "Synthetic" };
        Service(p).Audit(car, new("actor", [CarRoles.Initiator]), "Created", "before");
        var entry = Assert.Single(p.Audit);
        Assert.Equal("actor", entry.ActorId);
        Assert.Equal("before", entry.OldValue);
        Assert.Contains("Synthetic", entry.NewValue);
    }
    [Fact]
    public async Task Repeated_enqueue_stages_one_item_per_event_and_recipient()
    {
        var p = new Persistence();
        var service = Service(p);
        var car = new CorrectiveAction { OwnerId = "owner", ApproverId = "approver", Number = "CAR-2026-0099" };
        await service.Enqueue(car, "Opened", "event");
        await service.Enqueue(car, "Opened", "event");
        Assert.Equal(3, p.Pending.Count);
        Assert.Equal(3, p.Pending.Select(x => x.DedupKey).Distinct().Count());
        Assert.All(p.Pending, n => Assert.Contains("https://localhost:7443", n.PayloadJson));
    }
    [Fact]
    public async Task Identity_role_port_preserves_assignment_rules()
    {
        var service = Service(new());
        Assert.True(await service.HasCapability("owner", false));
        Assert.False(await service.HasCapability("owner", true));
        Assert.True(await service.HasCapability("approver", true));
        Assert.False(await service.HasCapability("missing", false));
    }
}
