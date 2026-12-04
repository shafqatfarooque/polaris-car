using System.ComponentModel.DataAnnotations;
using Car.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Car.Api.Contracts;

public sealed class CreateAccountInput
{
    [Required, EmailAddress, MaxLength(256)] public string Email { get; set; } = "";
    [Required, MaxLength(100)] public string DisplayName { get; set; } = "";
    [Required, MinLength(12), MaxLength(128)] public string Password { get; set; } = "";
    [Required] public string Role { get; set; } = "";
}
