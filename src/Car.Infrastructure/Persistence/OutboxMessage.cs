using Car.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Car.Api.Infrastructure.Persistence;

public sealed class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid(); public Guid? CarId
    {
        get; set;
    }
    public string EventId { get; set; } = "";
    public string EventType { get; set; } = "";
    public string Channel { get; set; } = "";
    public string Recipient { get; set; } = ""; public string PayloadJson { get; set; } = ""; public string DedupKey { get; set; } = "";
    public DateTimeOffset CreatedAtUtc
    {
        get; set;
    }
    public DateTimeOffset NextAttemptAtUtc
    {
        get; set;
    }
    public DateTimeOffset? SentAtUtc
    {
        get; set;
    }
    public int Attempts
    {
        get; set;
    }
    public string? LastError
    {
        get; set;
    }
}
