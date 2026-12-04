using System.Text.Json;
using Car.Domain;
using Azure;
using Azure.Identity;
using Azure.Communication.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
namespace Car.Api.Infrastructure.Notifications;

public sealed class ReminderJob(IServiceScopeFactory scopes, TimeProvider clock, ILogger<ReminderJob> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await RunAsync(scope.ServiceProvider, clock, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception) { log.LogError("Reminder job failed; check database readiness."); }
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(1), clock, ct);
            }
            catch (OperationCanceledException) { break; }
        }
    }
    public static async Task RunAsync(IServiceProvider services, TimeProvider clock, CancellationToken ct)
    {
        var db = services.GetRequiredService<CarDb>();
        var rules = services.GetRequiredService<CarService>();
        var config = services.GetRequiredService<IConfiguration>();
        var local = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(config["PlantTimeZone"] ?? "Asia/Kolkata"));
        if (local.Hour < 7)
            return;
        var today = DateOnly.FromDateTime(local.DateTime);
        var soon = today.AddDays(3);
        var cars = await db.Cars.Where(c => c.Status != CarStatus.Draft && c.Status != CarStatus.Closed && c.Status != CarStatus.Cancelled && c.DueDate <= soon).ToListAsync(ct);
        foreach (var car in cars)
        {
            var ev = car.DueDate == soon ? "DueSoon" : car.DueDate < today ? "Overdue" : null;
            if (ev != null)
                await rules.Enqueue(car, ev, $"{ev}:{car.Id}:{today:yyyy-MM-dd}", ct);
        }
        var overdue = cars.Where(c => c.DueDate < today).ToArray();
        var key = $"overdue-digest:{today:yyyy-MM-dd}";
        if (overdue.Length > 0 && !await db.Outbox.AnyAsync(x => x.DedupKey == key, ct))
            db.Outbox.Add(new()
            {
                EventId = key,
                EventType = "OverdueDigest",
                Channel = "Teams",
                Recipient = "test-channel",
                DedupKey = key,
                PayloadJson = JsonSerializer.Serialize(overdue.Select(c => new NotificationPayload(c.Number, c.Title, c.Severity.ToString(), c.Status.ToString(), c.DueDate?.ToString("yyyy-MM-dd"), "Overdue", $"{config["PublicOrigin"] ?? "https://localhost:7443"}/?car={c.Id}"))),
                CreatedAtUtc = clock.GetUtcNow(),
                NextAttemptAtUtc = clock.GetUtcNow()
            });
        await db.SaveChangesAsync(ct);
    }
}
