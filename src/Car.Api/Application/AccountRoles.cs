using System.ComponentModel.DataAnnotations;
using Car.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Car.Api.Application;

public static class AccountRoles
{
    public const string Administrator = "Account.Administrator";
}
