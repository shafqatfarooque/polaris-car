using Microsoft.Agents.Hosting.AspNetCore;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Car.Api;
using Car.Domain;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Azure.Monitor.OpenTelemetry.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
// Default builder loads User Secrets only in Development; environment overrides remain authoritative.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<CarDb>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("CarDb") ?? "Server=.\\SQLEXPRESS;Database=PolarisCar;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"));
builder.Services.AddIdentityCore<AppUser>(o => { o.Password.RequiredLength = 12; o.User.RequireUniqueEmail = true; o.Lockout.MaxFailedAccessAttempts = 5; o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10); })
 .AddRoles<IdentityRole>().AddEntityFrameworkStores<CarDb>().AddDefaultTokenProviders();
var signingKey = builder.Configuration["Jwt:SigningKey"];
// CLI migration/bootstrap may run without web authentication secrets; serving HTTP never may.
var cli = args.Contains("--configure-local-access") || args.Contains("--provision-demo-users") || args.Contains("--bootstrap") || args.Contains("--migrate") || AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Microsoft.EntityFrameworkCore.Design");
if (!cli && (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)) throw new InvalidOperationException("Configure Jwt:SigningKey (at least 32 random bytes) using User Secrets before starting. See README.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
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
builder.Services.AddProblemDetails();
builder.Services.AddScoped<CarService>();
var keyFolder = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "../../.local/keys"));
Directory.CreateDirectory(keyFolder);
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("polaris-car").PersistKeysToFileSystem(new DirectoryInfo(keyFolder));
if (OperatingSystem.IsWindows()) dataProtection.ProtectKeysWithDpapi();
builder.Services.AddSingleton<IAttachmentStore, PrivateFileStore>();
builder.Services.AddScoped<INotificationSender, ConfiguredNotificationSender>();
builder.Services.AddScoped<ITeamsNotificationSender, TeamsNotificationSender>();
if (builder.Configuration.GetValue<bool>("Notifications:Teams:Enabled")) builder.Services.AddAgentCore<CloudAdapter>();
if (!cli) { builder.Services.AddHostedService<OutboxDispatcher>(); builder.Services.AddHostedService<ReminderJob>(); }
if (!string.IsNullOrWhiteSpace(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"])) builder.Services.AddOpenTelemetry().UseAzureMonitor();
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 27 * 1024 * 1024);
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
    try
    {
        await next();
    }
    catch (Exception ex) when (!ctx.Response.HasStarted)
    {
        var status = ex switch
        {
            ApiFault f => f.Status,
            DbUpdateConcurrencyException => 409,
            InvalidDataException => 400,
            BadHttpRequestException => 400,
            DbUpdateException => 409,
            _ => 500
        };
        var detail = ex switch
        {
            ApiFault f => f.Message,
            DbUpdateConcurrencyException => "This CAR changed. Reload before saving.",
            InvalidDataException f => f.Message,
            BadHttpRequestException => "Invalid request body or upload limit exceeded.",
            DbUpdateException => "The request conflicted with another change. Reload and retry.",
            _ => "The request could not be completed."
        };
        if (status == 500)
            app.Logger.LogError("Request failed: {ExceptionType} Trace {Trace}", ex.GetType().Name, ctx.TraceIdentifier);
        await Results.Problem(statusCode: status, detail: detail).ExecuteAsync(ctx);
    }
});
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapOpenApi().RequireAuthorization("CarRole");
app.MapGet("/health", () => Results.Ok(new { status = "live" })).AllowAnonymous();
app.MapGet("/health/ready", async (CarDb db, IAttachmentStore store, CancellationToken ct) => await db.Database.CanConnectAsync(ct) && store.Ready ? Results.Ok(new { status = "ready" }) : Results.StatusCode(503)).AllowAnonymous();
app.Map("/api/{**path}", () => Results.NotFound()).RequireAuthorization("CarRole");
app.MapFallbackToFile("index.html").AllowAnonymous();
app.Run();
public partial class Program
{
}


