using System.Text.Json;
using Car.Api;
using Car.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
namespace Car.Tests;

public class TeamsNotificationTests
{
    private static string Payload() => JsonSerializer.Serialize(new NotificationPayload("CAR-2026-0001", "Synthetic defect", "High", "Open", "2026-12-31", "Opened", "https://localhost:7443/?car=test"));
    [Fact]
    public void FR40_Teams_card_contains_safe_summary()
    {
        var activity = TeamsNotificationSender.BuildActivity(Payload());
        var card = Assert.Single(activity.Attachments);
        Assert.Equal("application/vnd.microsoft.card.adaptive", card.ContentType);
        var json = JsonSerializer.Serialize(card.Content);
        Assert.Contains("CAR-2026-0001", json);
        Assert.Contains("Synthetic defect", json);
        Assert.Contains("Action.OpenUrl", json);
        Assert.Contains("https://localhost:7443/", json);
        Assert.DoesNotContain("RootCause", json);
        Assert.DoesNotContain("Description", json);
    }
    [Fact]
    public void FR43_Digest_card_supports_multiple_cars()
    {
        var activity = TeamsNotificationSender.BuildActivity("[" + Payload() + "," + Payload() + "]");
        var content = JsonSerializer.SerializeToElement(Assert.Single(activity.Attachments).Content);
        Assert.Equal(2, content.GetProperty("body").GetArrayLength());
    }
    [Fact]
    public async Task FR46_Unconfigured_teams_fails_closed_without_network()
    {
        var configuration = new ConfigurationBuilder().Build();
        using var services = new ServiceCollection().BuildServiceProvider();
        var sender = new TeamsNotificationSender(configuration, services);
        await Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendAsync(new() { Channel = "Teams", PayloadJson = Payload() }, default));
    }
    [Fact]
    public async Task FR46_Unsafe_teams_service_host_is_rejected_before_sdk_resolution()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Notifications:Teams:Enabled"] = "true",
            ["Connections:ServiceConnection:Settings:ClientId"] = "synthetic-app",
            ["Notifications:Teams:TenantId"] = "synthetic-tenant",
            ["Notifications:Teams:TestConversationId"] = "test-channel",
            ["Notifications:Teams:ServiceUrl"] = "https://unapproved.example/"
        }).Build();
        using var services = new ServiceCollection().BuildServiceProvider();
        var sender = new TeamsNotificationSender(configuration, services);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendAsync(new() { Channel = "Teams", PayloadJson = Payload() }, default));
        Assert.Contains("approved public Azure", error.Message);
    }
}
