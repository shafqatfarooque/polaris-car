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
  public static readonly string Key=Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64));
  public Factory(){Environment.SetEnvironmentVariable("Jwt__SigningKey",Key);}
  protected override void ConfigureWebHost(IWebHostBuilder builder)=>builder.UseEnvironment("Testing").ConfigureServices(s=>{
   var workers=s.Where(d=>d.ServiceType==typeof(Microsoft.Extensions.Hosting.IHostedService)).ToArray();foreach(var worker in workers)s.Remove(worker);
  });
 }
 public static IEnumerable<object[]> Routes()=>new[]{"/api/v1/me","/api/v1/users","/api/v1/cars","/api/v1/dashboard","/api/v1/cars/11111111-1111-1111-1111-111111111111/history","/api/v1/cars/11111111-1111-1111-1111-111111111111/attachments","/api/unknown"}.Select(x=>new object[]{x});
 [Theory,MemberData(nameof(Routes))]
 public async Task NFR01_Anonymous_api_denied(string path){using var f=new Factory();using var client=f.CreateClient(new(){BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync(path)).StatusCode);}
 [Fact]public async Task NFR01_No_role_denied()
 {
  using var f=new Factory();using var client=f.CreateClient(new(){BaseAddress=new Uri("https://localhost")});
  var jwt=new JwtSecurityToken("polaris-car","polaris-car",[new Claim(ClaimTypes.NameIdentifier,"synthetic-no-role")],DateTime.UtcNow.AddMinutes(-1),DateTime.UtcNow.AddMinutes(5),new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Factory.Key)),SecurityAlgorithms.HmacSha256));
  client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",new JwtSecurityTokenHandler{OutboundClaimTypeMap=new Dictionary<string,string>()}.WriteToken(jwt));
  Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync("/api/v1/cars")).StatusCode);
 }
}

