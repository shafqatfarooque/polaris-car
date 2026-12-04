using Car.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Car.Api.Infrastructure.Persistence;

public sealed class Attachment
{
    public Guid Id { get; set; } = Guid.NewGuid(); public Guid CarId
    {
        get; set;
    }
    public string OriginalName { get; set; } = ""; public string StorageKey { get; set; } = ""; public string ContentType { get; set; } = "";
    public long SizeBytes
    {
        get; set;
    }
    public string Sha256 { get; set; } = ""; public string UploadedBy { get; set; } = "";
    public DateTimeOffset UploadedAtUtc
    {
        get; set;
    }
    public string? DeletedBy
    {
        get; set;
    }
    public DateTimeOffset? DeletedAtUtc
    {
        get; set;
    }
}
