using System.Text.Json;
using Car.Domain;
using Azure;
using Azure.Identity;
using Azure.Communication.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
namespace Car.Api.Infrastructure.Notifications;

public sealed class ConfiguredNotificationSender(IConfiguration config, UserManager<AppUser> users, ITeamsNotificationSender teams) : INotificationSender
{
    public async Task SendAsync(OutboxMessage message, CancellationToken ct)
    {
        if (message.Channel == "Teams")
        {
            await teams.SendAsync(message, ct);
            return;
        }
        if (message.Channel != "Email")
            throw new InvalidDataException("Unsupported notification channel.");
        var endpoint = config["Notifications:AcsEndpoint"];
        var sender = config["Notifications:SenderAddress"];
        var redirect = NotificationSafety.TestDestination(config["Notifications:TestEmail"]);
        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(sender))
            throw new InvalidOperationException("ACS email is not configured; message remains queued.");
        if (await users.FindByIdAsync(message.Recipient) is null)
            throw new InvalidOperationException("Notification recipient does not resolve to an application user.");
        var payload = JsonSerializer.Deserialize<NotificationPayload>(message.PayloadJson) ?? throw new InvalidDataException("Invalid notification payload.");
        var content = new EmailContent($"{payload.Number}: {payload.Changed}") { PlainText = $"{payload.Number}\n{payload.Title}\nSeverity: {payload.Severity}\nStatus: {payload.Status}\nDue: {payload.DueDate}\nChange: {payload.Changed}\n{payload.Link}" };
        var client = new EmailClient(new Uri(endpoint), new DefaultAzureCredential());
        await client.SendAsync(WaitUntil.Completed, new EmailMessage(sender, redirect, content), ct);
    }
}
