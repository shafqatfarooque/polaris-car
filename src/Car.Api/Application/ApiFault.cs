using System.Security.Claims;
using System.Text.Json;
using Car.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Car.Api.Application;

public sealed class ApiFault(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}
