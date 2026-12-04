using System.ComponentModel.DataAnnotations;
using Car.Domain;
namespace Car.Api.Contracts;

public sealed class LoginInput
{
    [Required, MaxLength(256)] public string Username { get; set; } = "";
    [Required, MaxLength(256)] public string Password { get; set; } = "";
}
