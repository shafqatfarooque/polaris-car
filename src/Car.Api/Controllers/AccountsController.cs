using System.ComponentModel.DataAnnotations;
using Car.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Car.Api.Controllers;

[ApiController, Route("api/v1/accounts"), Authorize(Roles = AccountRoles.Administrator)]
public sealed class AccountsController(CarDb db, UserManager<AppUser> users) : ControllerBase
{
    [HttpGet]
    public async Task<object> List()
    {
        var result = new List<object>();
        foreach (var user in await users.Users.OrderBy(u => u.UserName).ToListAsync())
            result.Add(new
            {
                user.Id,
                user.DisplayName,
                email = user.Email,
                roles = await users.GetRolesAsync(user)
            });
        return result;
    }
    [HttpPost]
    public async Task<IActionResult> Create(CreateAccountInput input)
    {
        if (!CarRoles.All.Contains(input.Role))
            throw new ApiFault(400, "Select Initiator, Owner or Approver. Administrator grants require protected local provisioning.");
        if (!input.Email.EndsWith("@acme.test", StringComparison.OrdinalIgnoreCase))
            throw new ApiFault(400, "Use a synthetic @acme.test address.");
        if (string.IsNullOrWhiteSpace(input.DisplayName))
            throw new ApiFault(400, "Display name is required.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var user = new AppUser { UserName = input.Email.Trim(), Email = input.Email.Trim(), DisplayName = input.DisplayName.Trim(), EmailConfirmed = true };
        Check(await users.CreateAsync(user, input.Password));
        Check(await users.AddToRoleAsync(user, input.Role));
        await tx.CommitAsync();
        return Created($"/api/v1/accounts", new
        {
            user.Id,
            user.DisplayName,
            email = user.Email,
            roles = new[] { input.Role }
        });
    }
    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new ApiFault(400, string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
