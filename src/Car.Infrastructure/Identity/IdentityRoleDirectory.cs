using Car.Application.Features.Cars.Ports;
using Microsoft.AspNetCore.Identity;
namespace Car.Infrastructure.Identity;

public sealed class IdentityRoleDirectory(UserManager<AppUser> users) : IRoleDirectory
{
    public async Task<IReadOnlyCollection<string>?> RolesForAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        return user is null ? null : (await users.GetRolesAsync(user)).ToArray();
    }
}
