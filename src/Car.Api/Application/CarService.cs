using System.Security.Claims;
using System.Text.Json;
using Car.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Car.Api.Application;

public sealed class CarService(CarDb db, UserManager<AppUser> users, TimeProvider clock, IConfiguration config)
{
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(config["PlantTimeZone"] ?? "Asia/Kolkata")).DateTime);
    public static Actor ActorOf(ClaimsPrincipal principal) => new(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", principal.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray());
    public async Task<CorrectiveAction> Load(Guid id, CancellationToken ct = default) => await db.Cars.SingleOrDefaultAsync(c => c.Id == id, ct) ?? throw new ApiFault(404, "CAR not found.");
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
        db.Entry(car).Property(c => c.RowVersion).OriginalValue = token;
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
        db.History.Add(new()
        {
            CarId = car.Id,
            ActorId = actor.Id,
            Action = action,
            OldValue = before,
            NewValue = JsonSerializer.Serialize(car),
            Comment = comment,
            ChangeSetId = change ?? Guid.NewGuid(),
            OccurredAtUtc = clock.GetUtcNow()
        });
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
        var u = await users.FindByIdAsync(id);
        if (u is null)
            return false;
        var roles = await users.GetRolesAsync(u);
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
         $"{config["PublicOrigin"] ?? "https://localhost:7443"}/?car={car.Id}");
        foreach (var target in NotificationRules.ForEvent(car, eventName))
        {
            var key = $"{eventKey}:{target.Channel}:{target.Recipient}";
            if (!await db.Outbox.AnyAsync(x => x.DedupKey == key, ct) && !db.Outbox.Local.Any(x => x.DedupKey == key))
                db.Outbox.Add(new()
                {
                    CarId = car.Id,
                    Channel = target.Channel,
                    Recipient = target.Recipient,
                    PayloadJson = JsonSerializer.Serialize(payload),
                    DedupKey = key,
                    CreatedAtUtc = clock.GetUtcNow(),
                    NextAttemptAtUtc = clock.GetUtcNow()
                });
        }
    }
}
