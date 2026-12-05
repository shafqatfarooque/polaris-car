using System.Net;
using System.Net.Mail;
using System.Text;
using Car.Domain;
using Microsoft.Extensions.Hosting;

namespace Car.Api.Infrastructure.Notifications;

// Local test adapter only. The existing outbox remains responsible for delivery retries.
public sealed class GmailSmtpNotificationSender(IConfiguration config, IHostEnvironment environment)
{
    public async Task SendAsync(NotificationPayload payload, CancellationToken ct)
    {
        if (!environment.IsDevelopment() || !config.GetValue<bool>("Notifications:Smtp:Enabled"))
            throw new InvalidOperationException("Gmail SMTP test delivery is disabled; message remains queued.");

        var username = config["Notifications:Smtp:Username"];
        var password = config["Notifications:Smtp:AppPassword"]?.Replace(" ", "");
        if (string.IsNullOrWhiteSpace(password) || password.Length != 16)
            throw new InvalidOperationException("Configure a Gmail App Password in local User Secrets.");

        using var message = CreateMessage(payload, username, config["Notifications:TestEmail"]);
        using var client = new SmtpClient("smtp.gmail.com", 587)
        {
            EnableSsl = true, // STARTTLS; never fall back to plaintext authentication.
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(username, password),
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 30000
        };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        await client.SendMailAsync(message, timeout.Token);
    }

    public static MailMessage CreateMessage(NotificationPayload payload, string? username, string? testInbox)
    {
        static MailAddress SingleAddress(string? address)
        {
            if (string.IsNullOrWhiteSpace(address) || address.IndexOfAny(['\r', '\n', ',', ';']) >= 0 ||
                !MailAddress.TryCreate(address, out var parsed) ||
                !string.Equals(parsed.Address, address, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Configure exactly one valid sender and approved test inbox.");
            return parsed;
        }
        var sender = SingleAddress(username);
        var recipient = SingleAddress(NotificationSafety.TestDestination(testInbox));
        var message = new MailMessage
        {
            From = sender,
            Subject = $"[CAR TEST] {payload.Number}: {payload.Changed}".Replace('\r', ' ').Replace('\n', ' '),
            Body = $"LOCAL TEST NOTIFICATION\n\n{payload.Number}\n{payload.Title}\nSeverity: {payload.Severity}\nStatus: {payload.Status}\nDue: {payload.DueDate}\nChange: {payload.Changed}\n{payload.Link}",
            IsBodyHtml = false,
            BodyEncoding = Encoding.UTF8,
            SubjectEncoding = Encoding.UTF8
        };
        message.To.Add(recipient);
        return message;
    }
}
