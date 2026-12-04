using Car.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Car.Api.Infrastructure.Persistence;

public sealed class IdempotencyRecord
{
    public Guid Id { get; set; } = Guid.NewGuid(); public string UserId { get; set; } = ""; public string Key { get; set; } = "";
    public string Operation { get; set; } = "Car.Create";
    public string StoredOutcome { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string RequestHash { get; set; } = ""; public Guid CarId
    {
        get; set;
    }
}
