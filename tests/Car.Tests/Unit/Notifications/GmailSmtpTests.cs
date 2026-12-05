using Car.Domain;
using Xunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting.Internal;

namespace Car.Tests;

public class GmailSmtpTests
{
    private static NotificationPayload Payload => new("CAR-TEST-001", "Synthetic <script>title</script>", "High", "Open", "2026-12-31", "Opened", "https://localhost:7443/?car=test");

    [Fact]
    public void Test_email_has_only_the_approved_inbox_and_plaintext_safe_payload()
    {
        using var message = GmailSmtpNotificationSender.CreateMessage(Payload, "sender@example.test", "test@example.test");
        Assert.Equal("test@example.test", Assert.Single(message.To).Address);
        Assert.Empty(message.CC);
        Assert.Empty(message.Bcc);
        Assert.False(message.IsBodyHtml);
        Assert.StartsWith("[CAR TEST]", message.Subject);
        Assert.Contains(Payload.Link, message.Body);
        Assert.Contains(Payload.Title, message.Body);
        Assert.Empty(message.Attachments);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("first@example.test,second@example.test")]
    [InlineData("first@example.test;second@example.test")]
    [InlineData("first@example.test\r\nBcc: other@example.test")]
    public void Missing_or_multiple_destinations_are_rejected(string? inbox)
    {
        Assert.Throws<InvalidOperationException>(() => GmailSmtpNotificationSender.CreateMessage(Payload, "sender@example.test", inbox));
    }

    [Fact]
    public void Subject_cannot_add_headers()
    {
        using var message = GmailSmtpNotificationSender.CreateMessage(Payload with { Changed = "Opened\r\nBcc: someone@example.test" }, "sender@example.test", "test@example.test");
        Assert.DoesNotContain('\r', message.Subject);
        Assert.DoesNotContain('\n', message.Subject);
    }

    [Theory]
    [InlineData("Development", false)]
    [InlineData("Production", true)]
    [InlineData("Testing", true)]
    public async Task Disabled_or_non_development_sender_cannot_connect(string environment, bool enabled)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Notifications:Smtp:Enabled"] = enabled.ToString() }).Build();
        var sender = new GmailSmtpNotificationSender(config, new HostingEnvironment { EnvironmentName = environment });
        await Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendAsync(Payload, CancellationToken.None));
    }
}
