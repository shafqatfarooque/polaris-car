using Car.Application.Features.Cars.Ports;
using Car.Infrastructure.Persistence;
using Car.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Agents.Hosting.AspNetCore;
namespace Car.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCarInfrastructure(this IServiceCollection services, IConfiguration configuration, string contentRoot, bool cli)
    {
        services.AddDbContext<CarDb>(o => o.UseSqlServer(configuration.GetConnectionString("CarDb") ?? "Server=.\\SQLEXPRESS;Database=PolarisCar;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"));
        services.AddIdentityCore<AppUser>(o => { o.Password.RequiredLength = 12; o.User.RequireUniqueEmail = true; o.Lockout.MaxFailedAccessAttempts = 5; o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10); })
         .AddRoles<IdentityRole>().AddEntityFrameworkStores<CarDb>().AddDefaultTokenProviders();
        var keyFolder = Path.GetFullPath(Path.Combine(contentRoot, "../../.local/keys"));
        Directory.CreateDirectory(keyFolder);
        var dataProtection = services.AddDataProtection().SetApplicationName("polaris-car").PersistKeysToFileSystem(new DirectoryInfo(keyFolder));
        if (OperatingSystem.IsWindows())
            dataProtection.ProtectKeysWithDpapi();
        services.AddSingleton<IAttachmentStore, PrivateFileStore>();
        services.AddScoped<INotificationSender, ConfiguredNotificationSender>();
        services.AddScoped<GmailSmtpNotificationSender>();
        services.AddScoped<ITeamsNotificationSender, TeamsNotificationSender>();
        if (configuration.GetValue<bool>("Notifications:Teams:Enabled"))
            services.AddAgentCore<CloudAdapter>();
        if (!cli)
        {
            services.AddHostedService<OutboxDispatcher>();
            services.AddHostedService<ReminderJob>();
        }

        services.AddScoped<ICarPersistence, EfCarPersistence>();
        services.AddScoped<IRoleDirectory, IdentityRoleDirectory>();
        return services;
    }
}
