using System.Text.Json;
using Car.Domain;
using Azure;
using Azure.Identity;
using Azure.Communication.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
namespace Car.Api.Infrastructure.Notifications;

public sealed class OutboxDispatcher(IServiceScopeFactory scopes, TimeProvider clock, ILogger<OutboxDispatcher> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await DispatchAsync(scope.ServiceProvider, clock, log, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception) { log.LogError("Outbox dispatcher failed; inspect configuration and database readiness."); }
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(15), clock, ct);
            }
            catch (OperationCanceledException) { break; }
        }
    }
    public static async Task DispatchAsync(IServiceProvider services, TimeProvider clock, ILogger log, CancellationToken ct)
    {
        var db = services.GetRequiredService<CarDb>();
        var sender = services.GetRequiredService<INotificationSender>();
        var now = clock.GetUtcNow();
        var rows = await db.Outbox.Where(x => x.SentAtUtc == null && x.Attempts < 8 && x.NextAttemptAtUtc <= now).OrderBy(x => x.CreatedAtUtc).Take(20).ToListAsync(ct);
        foreach (var row in rows)
        {
            try
            {
                await sender.SendAsync(row, ct);
                row.SentAtUtc = clock.GetUtcNow();
                row.LastError = null;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception) { row.Attempts++; row.LastError = "Delivery failed. Check approved sender configuration and provider diagnostics."; row.NextAttemptAtUtc = clock.GetUtcNow().AddSeconds(Math.Min(3600, Math.Pow(2, row.Attempts) * 15)); if (row.Attempts >= 8) log.LogError("Outbox retries exhausted for message {MessageId}", row.Id); }
            await db.SaveChangesAsync(ct);
        }
        if (await db.Outbox.AnyAsync(x => x.SentAtUtc == null && x.CreatedAtUtc < now.AddMinutes(-15), ct))
            log.LogWarning("Oldest unsent outbox message exceeds 15 minutes.");
    }
}
