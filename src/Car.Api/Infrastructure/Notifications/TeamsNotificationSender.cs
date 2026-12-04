using System.Text.Json;
using Car.Domain;
using Microsoft.Agents.Authentication;
using Microsoft.Agents.Builder;
using Microsoft.Agents.Core.Models;
using Microsoft.Agents.Hosting.AspNetCore;
namespace Car.Api.Infrastructure.Notifications;

public sealed class TeamsNotificationSender(IConfiguration config, IServiceProvider services) : ITeamsNotificationSender
{
    public async Task SendAsync(OutboxMessage message, CancellationToken ct)
    {
        if (!config.GetValue<bool>("Notifications:Teams:Enabled"))
            throw new InvalidOperationException("Teams is disabled pending approved test resources.");
        var appId = Required("Connections:ServiceConnection:Settings:ClientId");
        var tenant = Required("Notifications:Teams:TenantId");
        var channel = Required("Notifications:Teams:TestConversationId");
        var endpoint = new Uri(Required("Notifications:Teams:ServiceUrl"), UriKind.Absolute);
        if (endpoint.Scheme != "https" || endpoint.Host != "smba.trafficmanager.net" || !endpoint.IsDefaultPort || !string.IsNullOrEmpty(endpoint.UserInfo))
            throw new InvalidOperationException("Teams service URL must be the approved public Azure Bot Service HTTPS endpoint.");
        var reference = new ConversationReference
        {
            ChannelId = "msteams",
            ServiceUrl = endpoint.AbsoluteUri,
            Agent = new ChannelAccount { Id = appId },
            Conversation = new ConversationAccount { Id = channel, IsGroup = true, TenantId = tenant }
        };
        var activity = BuildActivity(message.PayloadJson);
        var adapter = services.GetRequiredService<CloudAdapter>();
        await adapter.ContinueConversationAsync(AgentClaims.CreateIdentity(appId), reference, async (context, token) =>
        {
            await context.SendActivityAsync(activity, token);
        }, ct);
    }
    private string Required(string key) => !string.IsNullOrWhiteSpace(config[key]) ? config[key]! : throw new InvalidOperationException("Missing approved Teams configuration: " + key);
    public static Activity BuildActivity(string json)
    {
        using var document = JsonDocument.Parse(json);
        var entries = document.RootElement.ValueKind == JsonValueKind.Array
         ? JsonSerializer.Deserialize<NotificationPayload[]>(json) ?? []
         : [JsonSerializer.Deserialize<NotificationPayload>(json) ?? throw new InvalidDataException("Invalid Teams payload.")];
        if (entries.Length is < 1 or > 100)
            throw new InvalidDataException("Teams card requires 1 to 100 safe CAR summaries.");
        var body = entries.Select(p => new
        {
            type = "TextBlock",
            wrap = true,
            text = $"{p.Number}: {p.Title}\nSeverity: {p.Severity} | Status: {p.Status}\nDue: {p.DueDate} | Change: {p.Changed}"
        }).ToArray();
        return new Activity
        {
            Type = "message",
            Summary = "CAR quality notification",
            Attachments = [new Microsoft.Agents.Core.Models.Attachment {
   ContentType="application/vnd.microsoft.card.adaptive",Content=new {
    type="AdaptiveCard",version="1.4",body,
    actions=entries.Select(p=> {
     if(!Uri.TryCreate(p.Link,UriKind.Absolute,out var link)||link.Scheme!="https")throw new InvalidDataException("Teams CAR links must use HTTPS.");
     return new {type="Action.OpenUrl",title=p.Number,url=link.AbsoluteUri};
    }).ToArray()
   }
  }]
        };
    }
}
