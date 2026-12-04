using System.Text.Json;
using Car.Domain;
using Azure;
using Azure.Identity;
using Azure.Communication.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
namespace Car.Api.Infrastructure.Notifications;

public interface INotificationSender
{
    Task SendAsync(OutboxMessage message, CancellationToken ct);
}
