using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Car.Api;
using Car.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Xunit;
namespace Car.Tests;

public class EndpointSecurityTests
{
    private sealed class Factory : WebApplicationFactory<Program>
    {
        public static readonly string Key = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64));
        public Factory()
        {
            Environment.SetEnvironmentVariable("Jwt__SigningKey", Key);
        }
        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Testing").ConfigureServices(s =>
        {
            var workers = s.Where(d => d.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService)).ToArray();
            foreach (var worker in workers)
                s.Remove(worker);
        });
    }
    public static IEnumerable<object[]> Routes() => new[] { "/api/v1/me", "/api/v1/users", "/api/v1/cars", "/api/v1/dashboard", "/api/v1/cars/11111111-1111-1111-1111-111111111111/history", "/api/v1/cars/11111111-1111-1111-1111-111111111111/attachments", "/api/unknown" }.Select(x => new object[] { x });
    [Theory, MemberData(nameof(Routes))]
    public async Task NFR01_Anonymous_api_denied(string path)
    {
        using var f = new Factory();
        using var client = f.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
    }
    [Fact]
    public async Task NFR01_No_role_denied()
    {
        using var f = new Factory();
        using var client = f.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost")
        });
        var jwt = new JwtSecurityToken("polaris-car", "polaris-car", [new Claim(ClaimTypes.NameIdentifier, "synthetic-no-role")], DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(5), new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Factory.Key)), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler { OutboundClaimTypeMap = new Dictionary<string, string>() }.WriteToken(jwt));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/cars")).StatusCode);
    }
    [Fact]
    public async Task NFR01_Login_attempts_are_bounded_even_without_valid_user_input()
    {
        using var factory = new Factory();
        using var client = factory.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost")
        });
        for (var attempt = 0; attempt < 10; attempt++)
        {
            using var response = await client.PostAsync("/auth/login", new StringContent("{}", Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        using var limited = await client.PostAsync("/auth/login", new StringContent("{}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal("application/problem+json", limited.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(limited.Headers.RetryAfter);
        var problem = System.Text.Json.JsonDocument.Parse(await limited.Content.ReadAsStringAsync());
        Assert.Equal(429, problem.RootElement.GetProperty("status").GetInt32());
        Assert.True(problem.RootElement.TryGetProperty("traceId", out _));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("signature")]
    [InlineData("unsigned")]
    public async Task Design_Jwt_rejects_invalid_token(string failure)
    {
        using var f = new Factory();
        using var client = f.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost")
        });
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, "synthetic-actor"), new Claim(ClaimTypes.Role, CarRoles.Initiator) };
        var credentials = failure == "unsigned" ? null : new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(failure == "signature" ? new string('z', 64) : Factory.Key)), SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(failure == "issuer" ? "untrusted" : "polaris-car", failure == "audience" ? "other-app" : "polaris-car", claims,
         DateTime.UtcNow.AddHours(-1), failure == "expired" ? DateTime.UtcNow.AddMinutes(-10) : DateTime.UtcNow.AddMinutes(5), credentials);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler { OutboundClaimTypeMap = new Dictionary<string, string>() }.WriteToken(jwt));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/me")).StatusCode);
    }
    [Fact]
    public async Task Design_Valid_signed_Jwt_preserves_actor_and_role()
    {
        using var f = new Factory();
        using var client = f.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost")
        });
        var jwt = new JwtSecurityToken("polaris-car", "polaris-car", [new Claim(ClaimTypes.NameIdentifier, "synthetic-actor"), new Claim(ClaimTypes.Role, CarRoles.Initiator)], DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(5), new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Factory.Key)), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler { OutboundClaimTypeMap = new Dictionary<string, string>() }.WriteToken(jwt));
        using var response = await client.GetAsync("/api/v1/me");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("synthetic-actor", json.RootElement.GetProperty("id").GetString());
        Assert.Equal(CarRoles.Initiator, json.RootElement.GetProperty("roles")[0].GetString());
    }

    [Theory]
    [InlineData(CarRoles.Initiator)]
    [InlineData(CarRoles.Owner)]
    [InlineData(CarRoles.Approver)]
    public async Task Accounts_Business_roles_cannot_manage_users(string role)
    {
        using var f = new Factory();
        using var client = f.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost")
        });
        var jwt = new JwtSecurityToken("polaris-car", "polaris-car", [new Claim(ClaimTypes.NameIdentifier, "synthetic"), new Claim(ClaimTypes.Role, role)], DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(5), new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Factory.Key)), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler { OutboundClaimTypeMap = new Dictionary<string, string>() }.WriteToken(jwt));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/accounts")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/v1/accounts", new StringContent("{}", Encoding.UTF8, "application/json"))).StatusCode);
    }
    [Fact]
    public async Task Accounts_Anonymous_cannot_manage_users()
    {
        using var f = new Factory();
        using var client = f.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost")
        });
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/accounts")).StatusCode);
    }

    [Theory]
    [InlineData(CarRoles.Owner)]
    [InlineData(CarRoles.Approver)]
    public async Task Only_initiators_can_create_requests(string role)
    {
        using var factory = new Factory();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var jwt = new JwtSecurityToken("polaris-car", "polaris-car", [new Claim(ClaimTypes.NameIdentifier, "synthetic"), new Claim(ClaimTypes.Role, role)], DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(5), new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Factory.Key)), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler { OutboundClaimTypeMap = new Dictionary<string, string>() }.WriteToken(jwt));
        using var response = await client.PostAsync("/api/v1/cars", new StringContent("""{"title":"Synthetic test","description":"Test description","source":"Internal Audit","severity":"Medium","plant":"Plant 1"}""", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
    [Fact]
    public async Task Browser_session_is_private_and_cross_origin_mutation_denied()
    {
        using var factory = new Factory();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/auth/session")).StatusCode);
        client.DefaultRequestHeaders.Add("Origin", "https://untrusted.example");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/auth/logout", new StringContent("{}", Encoding.UTF8, "application/json"))).StatusCode);
    }

    [Fact]
    public async Task Authentication_errors_include_safe_problem_details()
    {
        using var factory = new Factory();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync("/api/v1/cars");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Sign in to continue.", problem.RootElement.GetProperty("detail").GetString());
        Assert.True(problem.RootElement.TryGetProperty("traceId", out _));
    }

}

