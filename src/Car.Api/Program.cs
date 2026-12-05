using Car.Infrastructure;
using Car.Application.Features.Cars;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Car.Api;
using Car.Domain;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Data.SqlClient;
using Azure.Monitor.OpenTelemetry.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
// Default builder loads User Secrets only in Development; environment overrides remain authoritative.
builder.Services.AddSingleton(TimeProvider.System);
var signingKey = builder.Configuration["Jwt:SigningKey"];
// CLI migration/bootstrap may run without web authentication secrets; serving HTTP never may.
var cli = args.Contains("--configure-local-access") || args.Contains("--provision-demo-users") || args.Contains("--bootstrap") || args.Contains("--migrate") || AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Microsoft.EntityFrameworkCore.Design");
if (!cli && (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)) throw new InvalidOperationException("Configure Jwt:SigningKey (at least 32 random bytes) using User Secrets before starting. See README.");
builder.Services.AddAuthentication("SessionOrBearer").AddPolicyScheme("SessionOrBearer", null, o =>
{
    o.ForwardDefaultSelector = ctx => ctx.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? JwtBearerDefaults.AuthenticationScheme : "Session";
}).AddCookie("Session", o =>
{
    o.Cookie.Name = "__Host-CarSession";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
    o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
    o.Events.OnValidatePrincipal = async ctx =>
    {
        var manager = ctx.HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<AppUser>>();
        var id = ctx.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var user = id is null ? null : await manager.FindByIdAsync(id);
        if (user is null || !user.IsActive || await manager.GetSecurityStampAsync(user) != ctx.Principal?.FindFirst("session_stamp")?.Value)
            ctx.RejectPrincipal();
        else
        {
            var roles = await manager.GetRolesAsync(user);
            if (!roles.Order().SequenceEqual(ctx.Principal!.FindAll(ClaimTypes.Role).Select(c => c.Value).Order())) ctx.RejectPrincipal();
        }
    };
}).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new()
    {
        ValidateIssuer = true,
        ValidIssuer = "polaris-car",
        ValidateAudience = true,
        ValidAudience = "polaris-car",
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey ?? new string('x', 64))),
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = ClaimTypes.Name,
        RoleClaimType = ClaimTypes.Role
    };
});
builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    o.AddPolicy("CarRole", p => p.RequireAuthenticatedUser().RequireAssertion(c => c.User.FindAll(ClaimTypes.Role).Any(r => CarRoles.All.Contains(r.Value))));
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        await Results.Problem(statusCode: 429, detail: "Too many attempts. Wait a minute before trying again.",
            extensions: new Dictionary<string, object?> { ["traceId"] = context.HttpContext.TraceIdentifier }).ExecuteAsync(context.HttpContext);
    };
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
     context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
     {
         PermitLimit = 10,
         Window = TimeSpan.FromMinutes(1),
         QueueLimit = 0,
         AutoReplenishment = true
     }));
});
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddScoped<CarService>();
builder.Services.AddSingleton(new CarServiceOptions(builder.Configuration["PlantTimeZone"] ?? "Asia/Kolkata", builder.Configuration["PublicOrigin"] ?? "https://localhost:7443"));
builder.Services.AddCarInfrastructure(builder.Configuration, builder.Environment.ContentRootPath, cli);
if (!string.IsNullOrWhiteSpace(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"])) builder.Services.AddOpenTelemetry().UseAzureMonitor();
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 21 * 1024 * 1024);
var app = builder.Build();
if (args.Contains("--configure-local-access"))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Local access provisioning is developer-only.");
    await DemoAccounts.ConfigureLocalAccessAsync(app.Services);
    return;
}
if (args.Contains("--provision-demo-users"))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Demo account provisioning is developer-only.");
    await DemoAccounts.ProvisionAsync(app.Services);
    return;
}
if (args.Contains("--migrate")) { using var scope = app.Services.CreateScope(); await scope.ServiceProvider.GetRequiredService<CarDb>().Database.MigrateAsync(); return; }
if (args.Contains("--bootstrap"))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Bootstrap is developer-only.");
    var seed = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "../../data/car-seed.csv"));
    await Bootstrap.RunAsync(app.Services, seed);
    return;
}
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.XContentTypeOptions = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
    ctx.Response.Headers.ContentSecurityPolicy = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; connect-src 'self'; img-src 'self' data:; object-src 'none'; frame-ancestors 'none'; base-uri 'self'";
    if (ctx.Request.Method is not ("GET" or "HEAD" or "OPTIONS") &&
        ctx.Request.Headers.Origin.Count > 0 &&
        ctx.Request.Headers.Origin.ToString() != $"{ctx.Request.Scheme}://{ctx.Request.Host}")
    {
        await Results.Problem(statusCode: 403, detail: "This request origin is not allowed.").ExecuteAsync(ctx);
        return;
    }
    try
    {
        await next();
    }
    catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested) { }
    catch (Exception ex) when (!ctx.Response.HasStarted)
    {
        var status = ex switch
        {
            ApiFault f => f.Status,
            DbUpdateConcurrencyException => 409,
            InvalidDataException => 400,
            BadHttpRequestException bad => bad.StatusCode,
            SqlException => 503,
            DbUpdateException => 409,
            _ => 500
        };
        var detail = ex switch
        {
            ApiFault f => f.Message,
            DbUpdateConcurrencyException => "This CAR changed. Reload before saving.",
            InvalidDataException f => f.Message,
            BadHttpRequestException bad when bad.StatusCode == 413 => "Maximum file size is 20 MB.",
            BadHttpRequestException => "The request body is invalid.",
            SqlException => "The data service is temporarily unavailable. Try again shortly.",
            DbUpdateException => "The request conflicted with another change. Reload and retry.",
            _ => "The request could not be completed."
        };
        if (status >= 500)
            app.Logger.LogError("Request failed: {ExceptionType} Trace {Trace}", ex.GetType().Name, ctx.TraceIdentifier);
        await Results.Problem(statusCode: status, detail: detail).ExecuteAsync(ctx);
    }
});
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseRouting();
app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    if (context.HttpContext.Request.Path.StartsWithSegments("/api") || context.HttpContext.Request.Path.StartsWithSegments("/auth"))
        await Results.Problem(statusCode: response.StatusCode, detail: response.StatusCode switch
        {
            401 => "Sign in to continue.",
            403 => "Your role or assignment does not allow this action.",
            404 => "The requested resource is unavailable.",
            _ => "The request could not be completed."
        }).ExecuteAsync(context.HttpContext);
});
app.UseRateLimiter();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapOpenApi().RequireAuthorization("CarRole");
app.MapGet("/health", () => Results.Ok(new { status = "live" })).AllowAnonymous();
app.MapGet("/health/ready", async (CarDb db, IAttachmentStore store, CancellationToken ct) => await db.Database.CanConnectAsync(ct) && store.Ready ? Results.Ok(new { status = "ready" }) : Results.Problem(statusCode: 503, detail: "Database or evidence storage is temporarily unavailable.")).AllowAnonymous();
app.Map("/api/{**path}", () => Results.NotFound()).RequireAuthorization("CarRole");
app.MapFallbackToFile("index.html").AllowAnonymous();
app.Run();
public partial class Program
{
}


