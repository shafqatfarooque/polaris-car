using Car.Domain;
using Microsoft.AspNetCore.Identity;
namespace Car.Api;

// Explicit local provisioning; no registration endpoint and no self-selected roles.
public static class DemoAccounts
{
 public static readonly (string Email,string Name,string Role)[] Accounts = [
  ("alex.morgan@acme.test","Alex Morgan",CarRoles.Initiator),
  ("sam.taylor@acme.test","Sam Taylor",CarRoles.Owner),
  ("jordan.lee@acme.test","Jordan Lee",CarRoles.Approver)
 ];
 public static async Task ProvisionAsync(IServiceProvider services)
 {
  using var scope=services.CreateScope();
  var users=scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
  var roles=scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
  var password=Environment.GetEnvironmentVariable("CAR_DEMO_PASSWORD");
  if(string.IsNullOrWhiteSpace(password))throw new InvalidOperationException("Set CAR_DEMO_PASSWORD locally before provisioning. Do not commit it.");
  foreach(var account in Accounts) {
   if(!await roles.RoleExistsAsync(account.Role))Check(await roles.CreateAsync(new IdentityRole(account.Role)));
   var user=await users.FindByNameAsync(account.Email);
   if(user is null) {
    user=new AppUser {UserName=account.Email,Email=account.Email,DisplayName=account.Name,EmailConfirmed=true};
    Check(await users.CreateAsync(user,password));
    Check(await users.AddToRoleAsync(user,account.Role));
    Console.WriteLine($"Created {account.Email}: {account.Name}, {account.Role}");
   } else {
    var assigned=await users.GetRolesAsync(user);
    if(user.DisplayName!=account.Name||assigned.Count!=1||assigned[0]!=account.Role)
     throw new InvalidOperationException($"Existing account {account.Email} differs; review it before changing roles.");
    Console.WriteLine($"Preserved {account.Email}; existing password and role unchanged.");
   }
  }
 }
 private static void Check(IdentityResult result) {
  if(!result.Succeeded)throw new InvalidOperationException(string.Join("; ",result.Errors.Select(e=>e.Description)));
 }
}
