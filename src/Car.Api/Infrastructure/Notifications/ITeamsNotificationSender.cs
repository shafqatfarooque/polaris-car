using System.Text.Json;
using Car.Domain;
using Microsoft.Agents.Authentication;
using Microsoft.Agents.Builder;
using Microsoft.Agents.Core.Models;
using Microsoft.Agents.Hosting.AspNetCore;
namespace Car.Api.Infrastructure.Notifications;

public interface ITeamsNotificationSender
{
    Task SendAsync(OutboxMessage message, CancellationToken ct);
}
// Destinations come only from locally configured test resources, never from outbox recipients.
