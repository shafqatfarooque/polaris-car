using Car.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Car.Api.Infrastructure.Persistence;

public sealed class CarHistory
{
    public Guid Id { get; set; } = Guid.NewGuid(); public Guid CarId
    {
        get; set;
    }
    public string ActorId { get; set; } = ""; public DateTimeOffset OccurredAtUtc
    {
        get; set;
    }
    public Guid ChangeSetId
    {
        get; set;
    }
    public string Action { get; set; } = "";
    public string FieldName { get; set; } = "Snapshot";
    public string? FromStatus { get; set; }
    public string? ToStatus { get; set; }
    public string? OldValue
    {
        get; set;
    }
    public string? NewValue
    {
        get; set;
    }
    public string? Comment
    {
        get; set;
    }
}
