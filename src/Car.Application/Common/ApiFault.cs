using System.Security.Claims;
using System.Text.Json;
using Car.Domain;

namespace Car.Api.Application;

public sealed class ApiFault(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}
