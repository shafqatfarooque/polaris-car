using Car.Domain;
using Microsoft.AspNetCore.Identity;
namespace Car.Api.Infrastructure.Provisioning;

// Explicit local provisioning; no registration endpoint and no self-selected roles.
public static class DemoAccounts
{
    public static readonly (string Email, string Name, string Role)[] Accounts = [
     ("alex.morgan@acme.test","Alex Morgan",CarRoles.Initiator),
  ("sam.taylor@acme.test","Sam Taylor",CarRoles.Owner),
  ("jordan.lee@acme.test","Jordan Lee",CarRoles.Approver)
    ];
    public static async Task ProvisionAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var password = Environment.GetEnvironmentVariable("CAR_DEMO_PASSWORD");
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Set CAR_DEMO_PASSWORD locally before provisioning. Do not commit it.");
        foreach (var account in Accounts)
        {
            if (!await roles.RoleExistsAsync(account.Role))
                Check(await roles.CreateAsync(new IdentityRole(account.Role)));
            var user = await users.FindByNameAsync(account.Email);
            if (user is null)
            {
                user = new AppUser { UserName = account.Email, Email = account.Email, DisplayName = account.Name, EmailConfirmed = true };
                Check(await users.CreateAsync(user, password));
                Check(await users.AddToRoleAsync(user, account.Role));
                Console.WriteLine($"Created {account.Email}: {account.Name}, {account.Role}");
            }
            else
            {
                var assigned = await users.GetRolesAsync(user);
                if (user.DisplayName != account.Name || assigned.Count != 1 || assigned[0] != account.Role)
                    throw new InvalidOperationException($"Existing account {account.Email} differs; review it before changing roles.");
                Console.WriteLine($"Preserved {account.Email}; existing password and role unchanged.");
            }
        }
    }
    public static async Task ConfigureLocalAccessAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var json = Environment.GetEnvironmentVariable("CAR_LOCAL_ACCOUNTS_JSON") ?? throw new InvalidOperationException("Provide local account credentials through the environment.");
        var credentials = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json)!;
        foreach (var account in Accounts)
        {
            var user = await users.FindByNameAsync(account.Email) ?? throw new InvalidOperationException("Provision named users first.");
            Check(await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), credentials[account.Email]));
        }
        if (!await roles.RoleExistsAsync(AccountRoles.Administrator))
            Check(await roles.CreateAsync(new IdentityRole(AccountRoles.Administrator)));
        const string email = "admin@acme.test";
        var admin = await users.FindByNameAsync(email);
        if (admin is null)
        {
            admin = new()
            {
                UserName = email,
                Email = email,
                DisplayName = "Account Administrator",
                EmailConfirmed = true
            };
            Check(await users.CreateAsync(admin, credentials[email]));
        }
        else
            Check(await users.ResetPasswordAsync(admin, await users.GeneratePasswordResetTokenAsync(admin), credentials[email]));
        if (!await users.IsInRoleAsync(admin, AccountRoles.Administrator))
            Check(await users.AddToRoleAsync(admin, AccountRoles.Administrator));
        Console.WriteLine("Updated local named passwords and provisioned account administrator. No passwords logged.");
    }
    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
