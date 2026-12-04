using System.Text.Json;
using Car.Domain;
using Azure;
using Azure.Identity;
using Azure.Communication.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
namespace Car.Api;
public interface INotificationSender { Task SendAsync(OutboxMessage message,CancellationToken ct); }
public sealed class ConfiguredNotificationSender(IConfiguration config,UserManager<AppUser> users,ITeamsNotificationSender teams) : INotificationSender
{
 public async Task SendAsync(OutboxMessage message,CancellationToken ct)
 {
  if(message.Channel=="Teams"){await teams.SendAsync(message,ct);return;}
  if(message.Channel!="Email")throw new InvalidDataException("Unsupported notification channel.");
  var endpoint=config["Notifications:AcsEndpoint"];var sender=config["Notifications:SenderAddress"];
  var redirect=NotificationSafety.TestDestination(config["Notifications:TestEmail"]);
  if(string.IsNullOrWhiteSpace(endpoint)||string.IsNullOrWhiteSpace(sender))throw new InvalidOperationException("ACS email is not configured; message remains queued.");
  if(await users.FindByIdAsync(message.Recipient) is null)throw new InvalidOperationException("Notification recipient does not resolve to an application user.");
  var payload=JsonSerializer.Deserialize<NotificationPayload>(message.PayloadJson)??throw new InvalidDataException("Invalid notification payload.");
  var content=new EmailContent($"{payload.Number}: {payload.Changed}") { PlainText=$"{payload.Number}\n{payload.Title}\nSeverity: {payload.Severity}\nStatus: {payload.Status}\nDue: {payload.DueDate}\nChange: {payload.Changed}\n{payload.Link}" };
  var client=new EmailClient(new Uri(endpoint),new DefaultAzureCredential());
  await client.SendAsync(WaitUntil.Completed,new EmailMessage(sender,redirect,content),ct);
 }
}
public sealed class OutboxDispatcher(IServiceScopeFactory scopes,TimeProvider clock,ILogger<OutboxDispatcher> log) : BackgroundService
{
 protected override async Task ExecuteAsync(CancellationToken ct)
 {
  while(!ct.IsCancellationRequested){try{using var scope=scopes.CreateScope();await DispatchAsync(scope.ServiceProvider,clock,log,ct);}catch(OperationCanceledException)when(ct.IsCancellationRequested){break;}catch(Exception){log.LogError("Outbox dispatcher failed; inspect configuration and database readiness.");}
   try{await Task.Delay(TimeSpan.FromSeconds(15),clock,ct);}catch(OperationCanceledException){break;}
  }
 }
 public static async Task DispatchAsync(IServiceProvider services,TimeProvider clock,ILogger log,CancellationToken ct)
 {
  var db=services.GetRequiredService<CarDb>();var sender=services.GetRequiredService<INotificationSender>();var now=clock.GetUtcNow();
  var rows=await db.Outbox.Where(x=>x.SentAtUtc==null&&x.Attempts<8&&x.NextAttemptAtUtc<=now).OrderBy(x=>x.CreatedAtUtc).Take(20).ToListAsync(ct);
  foreach(var row in rows){try{await sender.SendAsync(row,ct);row.SentAtUtc=clock.GetUtcNow();row.LastError=null;}
   catch(OperationCanceledException)when(ct.IsCancellationRequested){throw;}
   catch(Exception){row.Attempts++;row.LastError="Delivery failed. Check approved sender configuration and provider diagnostics.";row.NextAttemptAtUtc=clock.GetUtcNow().AddSeconds(Math.Min(3600,Math.Pow(2,row.Attempts)*15));if(row.Attempts>=8)log.LogError("Outbox retries exhausted for message {MessageId}",row.Id);}
   await db.SaveChangesAsync(ct);
  }
  if(await db.Outbox.AnyAsync(x=>x.SentAtUtc==null&&x.CreatedAtUtc<now.AddMinutes(-15),ct))log.LogWarning("Oldest unsent outbox message exceeds 15 minutes.");
 }
}
public sealed class ReminderJob(IServiceScopeFactory scopes,TimeProvider clock,ILogger<ReminderJob> log) : BackgroundService
{
 protected override async Task ExecuteAsync(CancellationToken ct)
 {
  while(!ct.IsCancellationRequested){try{using var scope=scopes.CreateScope();await RunAsync(scope.ServiceProvider,clock,ct);}catch(OperationCanceledException)when(ct.IsCancellationRequested){break;}catch(Exception){log.LogError("Reminder job failed; check database readiness.");}
   try{await Task.Delay(TimeSpan.FromMinutes(1),clock,ct);}catch(OperationCanceledException){break;}
  }
 }
 public static async Task RunAsync(IServiceProvider services,TimeProvider clock,CancellationToken ct)
 {
  var db=services.GetRequiredService<CarDb>();var rules=services.GetRequiredService<CarService>();var config=services.GetRequiredService<IConfiguration>();
  var local=TimeZoneInfo.ConvertTime(clock.GetUtcNow(),TimeZoneInfo.FindSystemTimeZoneById(config["PlantTimeZone"]??"Asia/Kolkata"));if(local.Hour<7)return;
  var today=DateOnly.FromDateTime(local.DateTime);var soon=today.AddDays(3);
  var cars=await db.Cars.Where(c=>c.Status!=CarStatus.Draft&&c.Status!=CarStatus.Closed&&c.Status!=CarStatus.Cancelled&&c.DueDate<=soon).ToListAsync(ct);
  foreach(var car in cars){var ev=car.DueDate==soon?"DueSoon":car.DueDate<today?"Overdue":null;if(ev!=null)await rules.Enqueue(car,ev,$"{ev}:{car.Id}:{today:yyyy-MM-dd}",ct);}
  var overdue=cars.Where(c=>c.DueDate<today).ToArray();var key=$"overdue-digest:{today:yyyy-MM-dd}";
  if(overdue.Length>0&&!await db.Outbox.AnyAsync(x=>x.DedupKey==key,ct))db.Outbox.Add(new(){Channel="Teams",Recipient="test-channel",DedupKey=key,PayloadJson=JsonSerializer.Serialize(overdue.Select(c=>new NotificationPayload(c.Number,c.Title,c.Severity.ToString(),c.Status.ToString(),c.DueDate?.ToString("yyyy-MM-dd"),"Overdue",$"{config["PublicOrigin"]??"https://localhost:7443"}/?car={c.Id}"))),CreatedAtUtc=clock.GetUtcNow(),NextAttemptAtUtc=clock.GetUtcNow()});
  await db.SaveChangesAsync(ct);
 }
}
