using Car.Application.Features.Cars;
using Car.Application.Features.Cars.Ports;
using System.Security.Claims;
using System.Text.Json;
using Car.Domain;

namespace Car.Api.Application;

public sealed class CarService(ICarPersistence db, IRoleDirectory users, TimeProvider clock, CarServiceOptions options)
{
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(options.PlantTimeZone)).DateTime);
    public static Actor ActorOf(ClaimsPrincipal principal) => new(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "", principal.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray());
    public async Task<CorrectiveAction> Load(Guid id, CancellationToken ct = default) => await db.FindAsync(id, ct) ?? throw new ApiFault(404, "CAR not found.");
    public void Version(CorrectiveAction car, string version)
    {
        byte[] token;
        try
        {
            token = Convert.FromBase64String(version);
        }
        catch (FormatException) { throw new ApiFault(400, "Invalid version token."); }
        if (!car.RowVersion.SequenceEqual(token))
            throw new ApiFault(409, "This CAR changed. Reload before saving.");
        db.SetOriginalVersion(car, token);
    }
    public object View(CorrectiveAction c, Actor actor) => new
    {
        c.Id,
        c.Number,
        c.Title,
        c.Description,
        c.Source,
        c.Severity,
        c.Plant,
        c.Line,
        c.PartNumber,
        c.InitiatorId,
        c.OwnerId,
        c.ApproverId,
        c.DueDate,
        c.ContainmentAction,
        c.RootCause,
        c.CorrectiveActionPlan,
        c.VerificationNotes,
        c.CancellationComment,
        c.Status,
        c.CreatedAtUtc,
        c.ClosedAtUtc,
        rowVersion = Convert.ToBase64String(c.RowVersion),
        allowedActions = CarWorkflow.Allowed(c, actor, Today),
        canEditDraft = !c.Final && c.Status == CarStatus.Draft && actor.Initiates && actor.Id == c.InitiatorId,
        canWork = CarWorkflow.CanWork(c, actor),
        canUpload = CarWorkflow.CanUpload(c, actor),
        canReassign = actor.Approves && !c.Final && c.Status != CarStatus.Draft
    };
    public void Audit(CorrectiveAction car, Actor actor, string action, string? before, string? comment = null, Guid? change = null)
    {
        var changeId = change ?? Guid.NewGuid();
        var now = clock.GetUtcNow();
        var after = JsonSerializer.Serialize(car);
        JsonDocument? previous = null;
        try
        {
            if (before is not null)
                previous = JsonDocument.Parse(before);
        }
        catch (JsonException) { /* Preserve legacy non-JSON audit inputs as snapshots. */ }
        using (previous)
        {
            var oldStatus = previous is null ? null : ReadStatus(previous.RootElement);
            if (action is "AttachmentAdded" or "AttachmentRemoved" or "Comment")
            {
                db.AddAudit(new AuditEntry(car.Id, actor.Id, action, null, comment ?? after, comment, changeId, now, action == "Comment" ? "Comment" : "Attachment", car.Status.ToString(), car.Status.ToString()));
                return;
            }
            if (previous is not null && previous.RootElement.ValueKind == JsonValueKind.Object)
            {
                using var current = JsonDocument.Parse(after);
                var changed = false;
                foreach (var property in current.RootElement.EnumerateObject())
                {
                    if (property.Name is "RowVersion" or "Final")
                        continue;
                    var hadValue = previous.RootElement.TryGetProperty(property.Name, out var old);
                    if (hadValue && old.GetRawText() == property.Value.GetRawText())
                        continue;
                    db.AddAudit(new AuditEntry(car.Id, actor.Id, action, hadValue ? old.GetRawText() : null, property.Value.GetRawText(), comment, changeId, now, property.Name, oldStatus, car.Status.ToString()));
                    changed = true;
                }
                if (changed)
                    return;
            }
            db.AddAudit(new AuditEntry(car.Id, actor.Id, action, before, after, comment, changeId, now, "Snapshot", oldStatus, car.Status.ToString()));
        }
    }
    private static string? ReadStatus(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty("Status", out var status))
            return null;
        return status.ValueKind == JsonValueKind.Number && status.TryGetInt32(out var number) && Enum.IsDefined(typeof(CarStatus), number)
            ? ((CarStatus)number).ToString() : status.ValueKind == JsonValueKind.String ? status.GetString() : null;
    }
    public async Task ValidateAssignments(CarInput fields)
    {
        if (!CarSources.All.Contains(fields.Source) || !Enum.IsDefined(fields.Severity))
            throw new ApiFault(400, "Invalid source or severity.");
        if (fields.OwnerId is not null && !await HasCapability(fields.OwnerId, false))
            throw new ApiFault(400, "Owner must have an owner role.");
        if (fields.ApproverId is not null && !await HasCapability(fields.ApproverId, true))
            throw new ApiFault(400, "Approver must have an approver role.");
    }
    public async Task<bool> HasCapability(string id, bool approve)
    {
        var roles = await users.RolesForAsync(id);
        if (roles is null)
            return false;
        return roles.Contains(CarRoles.Approver) || !approve && roles.Contains(CarRoles.Owner);
    }
    public static void Apply(CorrectiveAction c, CarInput f)
    {
        c.Title = f.Title.Trim();
        c.Description = f.Description.Trim();
        c.Source = f.Source;
        c.Severity = f.Severity;
        c.Plant = f.Plant.Trim();
        c.Line = f.Line?.Trim();
        c.PartNumber = f.PartNumber?.Trim();
        c.OwnerId = f.OwnerId;
        c.ApproverId = f.ApproverId;
        c.DueDate = f.DueDate;
    }
    public async Task Enqueue(CorrectiveAction car, string eventName, string eventKey, CancellationToken ct = default)
    {
        var payload = new NotificationPayload(car.Number, car.Title, car.Severity.ToString(), car.Status.ToString(), car.DueDate?.ToString("yyyy-MM-dd"), eventName,
         $"{options.PublicOrigin}/?car={car.Id}");
        foreach (var target in NotificationRules.ForEvent(car, eventName))
        {
            var key = $"{eventKey}:{target.Channel}:{target.Recipient}";
            if (!await db.HasNotificationAsync(key, ct))
                db.AddNotification(new PendingNotification(car.Id, target.Channel, target.Recipient, JsonSerializer.Serialize(payload), key, clock.GetUtcNow(), clock.GetUtcNow(), eventKey, eventName));
        }
    }
}
