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
    [Fact]
    public void Field_edits_record_specific_old_and_new_values()
    {
        var p = new Persistence();
        var car = new CorrectiveAction { Title = "Before", Status = CarStatus.Containment };
        var before = System.Text.Json.JsonSerializer.Serialize(car);
        car.Title = "After";
        Service(p).Audit(car, new("owner", [CarRoles.Owner]), "DraftEdited", before);
        var entry = Assert.Single(p.Audit);
        Assert.Equal("Title", entry.FieldName);
        Assert.Equal("\"Before\"", entry.OldValue);
        Assert.Equal("\"After\"", entry.NewValue);
        Assert.Equal("Containment", entry.FromStatus);
        Assert.Equal("Containment", entry.ToStatus);
    }
    [Fact]
    public void Transition_fields_share_change_set_and_actor()
    {
        var p = new Persistence();
        var car = new CorrectiveAction { Status = CarStatus.Verification };
        var before = System.Text.Json.JsonSerializer.Serialize(car);
        car.Status = CarStatus.Closed;
        car.ClosedAtUtc = DateTimeOffset.UtcNow;
        var change = Guid.NewGuid();
        Service(p).Audit(car, new("approver", [CarRoles.Approver]), "Transition", before, "Verified", change);
        Assert.Equal(2, p.Audit.Count);
        Assert.All(p.Audit, e => { Assert.Equal(change, e.ChangeSetId); Assert.Equal("Verification", e.FromStatus); Assert.Equal("Closed", e.ToStatus); Assert.Equal("approver", e.ActorId); });
        Assert.Contains(p.Audit, e => e.FieldName == "Status");
    }
    [Fact]
    public void Attachment_audit_records_file_metadata_without_inventing_field_edits()
    {
        var p = new Persistence();
        Service(p).Audit(new(), new("creator", [CarRoles.Initiator]), "AttachmentAdded", null, "{\"Id\":\"synthetic-file\"}");
        var entry = Assert.Single(p.Audit);
        Assert.Equal("Attachment", entry.FieldName);
        Assert.Contains("synthetic-file", entry.NewValue);
    }

}
