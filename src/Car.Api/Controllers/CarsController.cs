using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Car.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Car.Api.Controllers;

[ApiController, Authorize(Policy = "CarRole"), Route("api/v1")]
public sealed class CarsController(CarDb db, CarService service, UserManager<AppUser> users, TimeProvider clock) : ControllerBase
{
    private Actor Actor => CarService.ActorOf(User);
    private IQueryable<CorrectiveAction> VisibleCars() => Actor.Approves ? db.Cars :
        db.Cars.Where(c => (Actor.Initiates && c.InitiatorId == Actor.Id) || (Actor.Owns && c.OwnerId == Actor.Id));
    private async Task<CorrectiveAction> Accessible(Guid id, CancellationToken ct)
    {
        if (!await VisibleCars().AnyAsync(c => c.Id == id, ct)) throw new ApiFault(404, "CAR not found.");
        return await service.Load(id, ct);
    }
    [HttpGet("me")] public object Me() => new { Actor.Id, Actor.Roles };
    [HttpGet("users")]
    public async Task<object> UsersList()
    {
        var result = new List<object>();
        foreach (var user in await users.Users.OrderBy(x => x.UserName).ToListAsync())
        {
            var roles = await users.GetRolesAsync(user);
            if (roles.Any(CarRoles.All.Contains))
                result.Add(new
                {
                    user.Id,
                    user.DisplayName,
                    username = user.UserName,
                    roles
                });
        }
        return result;
    }
    [HttpGet("cars")]
    public async Task<object> List(string? status = null, string? severity = null, string? plant = null, string? owner = null, bool? overdue = null, bool? actionable = null, string? search = null, string sort = "created", int page = 1, int size = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        size = Math.Clamp(size, 1, 100);
        var q = VisibleCars().AsNoTracking();
        if (actionable == true)
            q = q.Where(c =>
                (Actor.Initiates && c.InitiatorId == Actor.Id && c.Status == CarStatus.Draft) ||
                (Actor.Owns && c.OwnerId == Actor.Id && (c.Status == CarStatus.Open || c.Status == CarStatus.Containment || c.Status == CarStatus.RootCauseAnalysis || c.Status == CarStatus.CorrectiveAction)) ||
                (Actor.Approves && c.Status == CarStatus.Verification));
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<CarStatus>(status, out var s))
                throw new ApiFault(400, "Invalid status.");
            q = q.Where(c => c.Status == s);
        }
        if (!string.IsNullOrWhiteSpace(severity))
        {
            if (!Enum.TryParse<Severity>(severity, out var s))
                throw new ApiFault(400, "Invalid severity.");
            q = q.Where(c => c.Severity == s);
        }
        if (!string.IsNullOrWhiteSpace(plant))
            q = q.Where(c => c.Plant == plant);
        if (!string.IsNullOrWhiteSpace(owner))
            q = q.Where(c => c.OwnerId == owner);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(c => c.Number.Contains(search) || c.Title.Contains(search) || c.PartNumber != null && c.PartNumber.Contains(search));
        if (overdue == true)
        {
            var today = service.Today;
            q = q.Where(c => c.DueDate < today && c.Status != CarStatus.Closed && c.Status != CarStatus.Cancelled);
        }
        var total = await q.CountAsync(ct);
        q = sort == "due" ? q.OrderBy(c => c.DueDate).ThenBy(c => c.Number) : q.OrderByDescending(c => c.CreatedAtUtc).ThenBy(c => c.Number);
        var rows = await q.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new
        {
            total,
            page,
            size,
            items = rows.Select(c => service.View(c, Actor))
        };
    }
    [HttpGet("dashboard")]
    public async Task<object> Dashboard(CancellationToken ct)
    {
        var today = service.Today;
        return new
        {
            total = await VisibleCars().CountAsync(ct),
            byStatus = await VisibleCars().GroupBy(x => x.Status).Select(g => new { status = g.Key, count = g.Count() }).ToListAsync(ct),
            bySeverity = await VisibleCars().GroupBy(x => x.Severity).Select(g => new { severity = g.Key, count = g.Count() }).ToListAsync(ct),
            overdue = await VisibleCars().CountAsync(c => c.DueDate < today && c.Status != CarStatus.Closed && c.Status != CarStatus.Cancelled, ct),
            today
        };
    }
    [HttpGet("cars/{id:guid}")] public async Task<object> Detail(Guid id, CancellationToken ct) => service.View(await Accessible(id, ct), Actor);
    [HttpGet("cars/{id:guid}/history")]
    public async Task<object> History(Guid id, CancellationToken ct)
    {
        await Accessible(id, ct);
        return await db.History.AsNoTracking().Where(x => x.CarId == id).OrderByDescending(x => x.OccurredAtUtc).ToListAsync(ct);
    }
    [HttpPost("cars")]
    public async Task<IActionResult> Create(CarInput input, CancellationToken ct)
    {
        if (!Actor.Initiates)
            throw new ApiFault(403, "Initiator role required.");
        var key = Request.Headers["Idempotency-Key"].ToString();
        if (key.Length is < 1 or > 100)
            throw new ApiFault(400, "Provide Idempotency-Key (1–100 characters).");
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(input))));
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var prior = await db.Idempotency.SingleOrDefaultAsync(x => x.UserId == Actor.Id && x.Operation == "Car.Create" && x.Key == key, ct);
        if (prior is not null)
        {
            if (prior.RequestHash != hash)
                throw new ApiFault(409, "Idempotency key was used for different input.");
            return Ok(service.View(await service.Load(prior.CarId, ct), Actor));
        }
        await service.ValidateAssignments(input);
        var next = await db.Database.SqlQueryRaw<long>("SELECT NEXT VALUE FOR CarNumbers AS Value").ToListAsync(ct);
        var car = new CorrectiveAction { InitiatorId = Actor.Id, Number = $"CAR-{clock.GetUtcNow().Year}-{next[0]:D4}", CreatedAtUtc = clock.GetUtcNow() };
        CarService.Apply(car, input);
        db.Cars.Add(car);
        service.Audit(car, Actor, "Created", null);
        var idempotency = new IdempotencyRecord()
        {
            UserId = Actor.Id,
            Key = key,
            RequestHash = hash,
            Operation = "Car.Create",
            CreatedAtUtc = clock.GetUtcNow(),
            StoredOutcome = "",
            CarId = car.Id
        };
        db.Idempotency.Add(idempotency);
        await db.SaveChangesAsync(ct);
        idempotency.StoredOutcome = JsonSerializer.Serialize(service.View(car, Actor), new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Created($"/api/v1/cars/{car.Id}", service.View(car, Actor));
    }
    [HttpPut("cars/{id:guid}")]
    public async Task<object> Edit(Guid id, DraftInput input, CancellationToken ct)
    {
        var car = await Accessible(id, ct);
        service.Version(car, input.RowVersion);
        if (car.Status != CarStatus.Draft || Actor.Id != car.InitiatorId || !Actor.Initiates)
            throw new ApiFault(403, "Only the creator may edit a Draft.");
        await service.ValidateAssignments(input.Fields);
        var before = JsonSerializer.Serialize(car);
        CarService.Apply(car, input.Fields);
        service.Audit(car, Actor, "DraftEdited", before);
        await db.SaveChangesAsync(ct);
        return service.View(car, Actor);
    }
    [HttpPut("cars/{id:guid}/work")]
    public async Task<object> Work(Guid id, StageInput input, CancellationToken ct)
    {
        var car = await Accessible(id, ct);
        service.Version(car, input.RowVersion);
        if (!CarWorkflow.CanWork(car, Actor))
            throw new ApiFault(403, "Assigned owner required for investigation; Approver required for verification.");
        var before = JsonSerializer.Serialize(car);
        bool invalid = (input.ContainmentAction != null && car.Status != CarStatus.Containment) || (input.RootCause != null && car.Status != CarStatus.RootCauseAnalysis) ||
         (input.CorrectiveActionPlan != null && car.Status != CarStatus.CorrectiveAction) || (input.VerificationNotes != null && (car.Status != CarStatus.Verification || !Actor.Approves));
        if (invalid)
            throw new ApiFault(409, "Fields can be edited only in their workflow stage.");
        if (input.ContainmentAction != null)
            car.ContainmentAction = input.ContainmentAction.Trim();
        if (input.RootCause != null)
            car.RootCause = input.RootCause.Trim();
        if (input.CorrectiveActionPlan != null)
            car.CorrectiveActionPlan = input.CorrectiveActionPlan.Trim();
        if (input.VerificationNotes != null)
            car.VerificationNotes = input.VerificationNotes.Trim();
        service.Audit(car, Actor, "WorkRecorded", before);
        await db.SaveChangesAsync(ct);
        return service.View(car, Actor);
    }
    [HttpPost("cars/{id:guid}/transitions")]
    public async Task<object> Transition(Guid id, TransitionInput input, CancellationToken ct)
    {
        var car = await Accessible(id, ct);
        service.Version(car, input.RowVersion);
        var result = CarWorkflow.Check(car, input.ToStatus, Actor, service.Today, input.Comment);
        if (!result.Allowed)
            throw new ApiFault(result.Status, result.Reason);
        if (input.ToStatus == CarStatus.Open)
        {
            if (car.OwnerId == null || !await service.HasCapability(car.OwnerId, false) || car.ApproverId == null || !await service.HasCapability(car.ApproverId, true))
                throw new ApiFault(400, "Invalid role assignments.");
        }
        var before = JsonSerializer.Serialize(car);
        var old = car.Status;
        car.Status = input.ToStatus;
        if (car.Status == CarStatus.Closed)
            car.ClosedAtUtc = clock.GetUtcNow();
        if (car.Status == CarStatus.Cancelled)
            car.CancellationComment = input.Comment;
        var change = Guid.NewGuid();
        service.Audit(car, Actor, "Transition", before, input.Comment, change);
        var ev = NotificationRules.Event(old, car.Status);
        if (ev != null)
            await service.Enqueue(car, ev, change.ToString(), ct);
        await db.SaveChangesAsync(ct);
        return service.View(car, Actor);
    }
    [HttpPost("cars/{id:guid}/reassign")]
    public async Task<object> Reassign(Guid id, ReassignInput input, CancellationToken ct)
    {
        var car = await Accessible(id, ct);
        service.Version(car, input.RowVersion);
        if (!Actor.Approves)
            throw new ApiFault(403, "Approver required.");
        if (car.Final || car.Status == CarStatus.Draft)
            throw new ApiFault(409, "Only an open CAR may be reassigned.");
        if (!await service.HasCapability(input.OwnerId, false))
            throw new ApiFault(400, "New owner must hold the owner role.");
        if (car.OwnerId == input.OwnerId)
            return service.View(car, Actor);
        var before = JsonSerializer.Serialize(car);
        car.OwnerId = input.OwnerId;
        var change = Guid.NewGuid();
        service.Audit(car, Actor, "Reassigned", before, null, change);
        await service.Enqueue(car, "Reassigned", change.ToString(), ct);
        await db.SaveChangesAsync(ct);
        return service.View(car, Actor);
    }
    [HttpPost("cars/{id:guid}/comments")]
    public async Task<object> Comment(Guid id, CommentInput input, CancellationToken ct)
    {
        var car = await Accessible(id, ct);
        service.Version(car, input.RowVersion);
        if (car.Final)
            throw new ApiFault(409, "Final CARs are read-only.");
        service.Audit(car, Actor, "Comment", JsonSerializer.Serialize(car), input.Comment.Trim());
        db.Entry(car).Property(c => c.Title).IsModified = true;
        await db.SaveChangesAsync(ct);
        return service.View(car, Actor);
    }
}
