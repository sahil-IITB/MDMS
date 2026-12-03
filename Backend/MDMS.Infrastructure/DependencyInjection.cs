using MDMS.Application.Features.Auth;
using MDMS.Application.Features.Enterprise;
using MDMS.Application.Features.Analytics;
using MDMS.Application.Features.Alerts;
using MDMS.Application.Features.AuditLogs;
using MDMS.Application.Features.Settings;
using MDMS.Application.Features.Meters;
using MDMS.Application.Features.Users;
using MDMS.Application.Features.Zones;
using MDMS.Infrastructure.Features.Meters;
using MDMS.Infrastructure.Features.Enterprise;
using MDMS.Infrastructure.Features.Analytics;
using MDMS.Infrastructure.Features.Alerts;
using MDMS.Infrastructure.Features.AuditLogs;
using MDMS.Infrastructure.Features.Settings;
using MDMS.Infrastructure.Features.Users;
using MDMS.Infrastructure.Features.Zones;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection is not configured.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IAuthService, IdentityAuthService>();
        services.AddScoped<IZoneQueryService, ZoneQueryService>();
        services.AddScoped<IZoneCommandService, ZoneCommandService>();
        services.AddScoped<IEnterpriseAnalyticsQueryService, EnterpriseAnalyticsQueryService>();
        services.AddScoped<IAlertQueryService, AlertQueryService>();
        services.AddScoped<IAlertCommandService, AlertCommandService>();
        services.AddScoped<IAuditLogQueryService, AuditLogQueryService>();
        services.AddScoped<IEnterpriseSettingsService, EnterpriseSettingsService>();
        services.AddScoped<IMeterQueryService, MeterQueryService>();
        services.AddScoped<IMeterCommandService, MeterCommandService>();
        services.AddScoped<IUserQueryService, UserQueryService>();
        services.AddScoped<IUserCommandService, UserCommandService>();
        services.AddScoped<IEnterpriseStatusCommandService, EnterpriseStatusCommandService>();

        return services;
    }
}
