using System.Data;
using System.Text.Json;
using Car.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
namespace Car.Api.Controllers;

[ApiController, Authorize(Policy = "CarRole"), Route("api/v1/cars/{id:guid}/attachments")]
public sealed class AttachmentsController(CarDb db, CarService service, IAttachmentStore store, TimeProvider clock) : ControllerBase
{
    private Actor Actor => CarService.ActorOf(User);
    private async Task<CorrectiveAction> Accessible(Guid id, CancellationToken ct)
    {
        var car = await service.Load(id, ct);
        if (!Actor.Approves && !(Actor.Initiates && car.InitiatorId == Actor.Id) && !(Actor.Owns && car.OwnerId == Actor.Id))
            throw new ApiFault(404, "CAR not found.");
        return car;
    }
    [HttpGet]
    public async Task<object> List(Guid id, CancellationToken ct)
    {
        await Accessible(id, ct);
        return await db.Attachments.AsNoTracking().Where(a => a.CarId == id && a.DeletedAtUtc == null).OrderByDescending(a => a.UploadedAtUtc)
         .Select(a => new { a.Id, a.OriginalName, a.ContentType, a.SizeBytes, a.Sha256, a.UploadedBy, a.UploadedAtUtc, canRemove = Actor.Approves || a.UploadedBy == Actor.Id }).ToListAsync(ct);
    }
    [HttpPost, RequestSizeLimit(21 * 1024 * 1024), DisableFormValueModelBinding]
    public async Task<IActionResult> Upload(Guid id, CancellationToken ct)
    {
        // Serializable metadata transaction and forced CAR version change protect final-state/count races.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var car = await Accessible(id, ct);
        service.Version(car, Request.Headers.IfMatch.ToString().Trim('"'));
        if (!CarWorkflow.CanUpload(car, Actor))
            throw new ApiFault(403, "Only initiator, assigned owner or Approver can upload to a nonfinal CAR.");
        if (await db.Attachments.CountAsync(a => a.CarId == id && a.DeletedAtUtc == null, ct) >= EvidenceRules.MaximumFiles)
            throw new ApiFault(400, "Maximum 20 active files per CAR.");
        if (!MediaTypeHeaderValue.TryParse(Request.ContentType, out var media) || !string.Equals(media.MediaType.Value, "multipart/form-data", StringComparison.OrdinalIgnoreCase))
            throw new ApiFault(400, "Multipart file upload required.");
        var boundary = HeaderUtilities.RemoveQuotes(media.Boundary).Value;
        if (string.IsNullOrEmpty(boundary) || boundary.Length > 128)
            throw new ApiFault(400, "Invalid multipart boundary.");
        var reader = new MultipartReader(boundary, Request.Body) { BodyLengthLimit = EvidenceRules.MaximumBytes + 1 };
        var section = await reader.ReadNextSectionAsync(ct) ?? throw new ApiFault(400, "File is required.");
        if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition) || !disposition.FileName.HasValue && !disposition.FileNameStar.HasValue)
            throw new ApiFault(400, "A file part is required.");
        var raw = HeaderUtilities.RemoveQuotes(disposition.FileNameStar.HasValue ? disposition.FileNameStar : disposition.FileName).Value ?? "evidence";
        var name = Path.GetFileName(raw.Replace('\\', '/'));
        name = new string(name.Where(c => !char.IsControl(c)).Take(200).ToArray());
        if (!EvidenceRules.Types.ContainsKey(Path.GetExtension(name)))
            throw new ApiFault(400, "File type is not allowed.");
        var stored = await store.WriteAsync(section.Body, ct);
        var committed = false;
        try
        {
            string type;
            using (var content = store.Open(stored.Key))
                type = await EvidenceRules.ValidateAsync(name, stored.Size, content, ct);
            if (await reader.ReadNextSectionAsync(ct) != null)
                throw new ApiFault(400, "Upload one file per request.");
            var attachment = new Attachment { CarId = id, OriginalName = name, StorageKey = stored.Key, ContentType = type, SizeBytes = stored.Size, Sha256 = stored.Hash, UploadedBy = Actor.Id, UploadedAtUtc = clock.GetUtcNow() };
            db.Attachments.Add(attachment);
            service.Audit(car, Actor, "AttachmentAdded", null, JsonSerializer.Serialize(new
            {
                attachment.Id,
                name,
                stored.Size,
                stored.Hash
            }));
            db.Entry(car).Property(x => x.Title).IsModified = true;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            committed = true;
            return Created($"/api/v1/cars/{id}/attachments/{attachment.Id}", new
            {
                attachment.Id,
                attachment.OriginalName,
                rowVersion = Convert.ToBase64String(car.RowVersion)
            });
        }
        finally { if (!committed) store.Discard(stored.Key); }
    }
    [HttpGet("{fileId:guid}")]
    public async Task<IActionResult> Download(Guid id, Guid fileId, CancellationToken ct)
    {
        await Accessible(id, ct);
        var file = await db.Attachments.SingleOrDefaultAsync(a => a.Id == fileId && a.CarId == id && a.DeletedAtUtc == null, ct) ?? throw new ApiFault(404, "Evidence not found.");
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(store.Open(file.StorageKey), file.ContentType, file.OriginalName);
    }
    [HttpDelete("{fileId:guid}")]
    public async Task<IActionResult> Remove(Guid id, Guid fileId, CancellationToken ct)
    {
        var car = await Accessible(id, ct);
        service.Version(car, Request.Headers.IfMatch.ToString().Trim('"'));
        var file = await db.Attachments.SingleOrDefaultAsync(a => a.Id == fileId && a.CarId == id && a.DeletedAtUtc == null, ct) ?? throw new ApiFault(404, "Evidence not found.");
        if (!CarWorkflow.CanRemove(car, Actor, file.UploadedBy))
            throw new ApiFault(403, "Only uploader or Approver may remove evidence from a nonfinal CAR.");
        file.DeletedBy = Actor.Id;
        file.DeletedAtUtc = clock.GetUtcNow();
        service.Audit(car, Actor, "AttachmentRemoved", null, JsonSerializer.Serialize(new
        {
            file.Id,
            file.OriginalName
        }));
        db.Entry(car).Property(x => x.Title).IsModified = true;
        await db.SaveChangesAsync(ct);
        return Ok(new
        {
            rowVersion = Convert.ToBase64String(car.RowVersion)
        });
    }
}


