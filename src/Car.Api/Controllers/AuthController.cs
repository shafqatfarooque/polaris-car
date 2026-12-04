using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
namespace Car.Api.Controllers;

[ApiController, Route("auth")]
public sealed class AuthController(UserManager<AppUser> users, IConfiguration config, TimeProvider clock) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginInput input)
    {
        var user = await users.FindByNameAsync(input.Username);
        if (user is null || !user.IsActive)
            return Unauthorized(new
            {
                detail = "Invalid credentials."
            });
        if (await users.IsLockedOutAsync(user))
            return Unauthorized(new
            {
                detail = "Invalid credentials or account temporarily locked."
            });
        if (!await users.CheckPasswordAsync(user, input.Password))
        {
            await users.AccessFailedAsync(user);
            return Unauthorized(new
            {
                detail = "Invalid credentials."
            });
        }
        await users.ResetAccessFailedCountAsync(user);
        var roles = await users.GetRolesAsync(user);
        var now = clock.GetUtcNow();
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.Id), new(ClaimTypes.Name, user.DisplayName), new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var key = config["Jwt:SigningKey"] ?? throw new InvalidOperationException("Signing key is not configured.");
        var token = new JwtSecurityToken("polaris-car", "polaris-car", claims, now.UtcDateTime, now.AddMinutes(30).UtcDateTime, new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256));
        return Ok(new
        {
            accessToken = new JwtSecurityTokenHandler { OutboundClaimTypeMap = new Dictionary<string, string>() }.WriteToken(token),
            expiresAt = now.AddMinutes(30),
            user = new
            {
                user.Id,
                user.DisplayName,
                roles
            }
        });
    }
}

