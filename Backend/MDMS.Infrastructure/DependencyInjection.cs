using MDMS.Application.Features.EndUser;
using MDMS.Application.Features.BulkCommands;
using MDMS.Infrastructure.Features.BulkCommands;
using MDMS.Application.Features.Auth;
using MDMS.Application.Features.Billing;
using MDMS.Application.Features.Enterprise;
using MDMS.Application.Features.Analytics;
using MDMS.Application.Features.Alerts;
using MDMS.Application.Features.AuditLogs;
using MDMS.Application.Features.Settings;
using MDMS.Application.Features.Meters;
using MDMS.Application.Features.Users;
using MDMS.Application.Features.Zones;
using MDMS.Infrastructure.Features.Meters;
using MDMS.Infrastructure.Features.Billing;
using MDMS.Infrastructure.Features.Enterprise;
using MDMS.Infrastructure.Features.Analytics;
using MDMS.Infrastructure.Features.Alerts;
using MDMS.Infrastructure.Features.AuditLogs;
using MDMS.Infrastructure.Features.Settings;
using MDMS.Infrastructure.Features.Users;
using MDMS.Infrastructure.Features.Zones;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using MDMS.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using System.Web;

namespace MDMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddMdmsPersistence(configuration);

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
        services.AddScoped<EndUserService>();
        services.AddScoped<IEndUserService>(serviceProvider =>
            serviceProvider.GetRequiredService<EndUserService>());
        services.AddScoped<IBillingService, BillingService>();
        services.AddScoped<IBillPaymentService, BillPaymentService>();
        services.AddSingleton<IPaymentGateway, MockPaymentGateway>();
        services.AddScoped<IZoneAdminService, ZoneAdminService>();
        services.AddSingleton<IMeterCommandPublisher, MeterCommandQueue>();
        services.AddScoped<BulkCommandService>();

        return services;
    }

    public static IServiceCollection AddMdmsPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? configuration["DATABASE_URL"]
            ?? throw new InvalidOperationException(
                "Database connection is not configured. Set ConnectionStrings:DefaultConnection or provide DATABASE_URL.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(NormalizeConnectionString(connectionString)));

        return services;
    }

    private static string NormalizeConnectionString(string connectionString)
    {
        if (!Uri.TryCreate(connectionString, UriKind.Absolute, out var uri) ||
            (uri.Scheme != "postgres" && uri.Scheme != "postgresql"))
        {
            return connectionString;
        }

        var credentials = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(credentials[0]),
            Password = credentials.Length > 1
                ? Uri.UnescapeDataString(credentials[1])
                : string.Empty
        };

        var query = HttpUtility.ParseQueryString(uri.Query);
        if (!string.IsNullOrWhiteSpace(query["sslmode"]))
        {
            builder["SSL Mode"] = NormalizeEnumValue(query["sslmode"]!);
        }

        if (!string.IsNullOrWhiteSpace(query["channel_binding"]))
        {
            builder["Channel Binding"] = NormalizeEnumValue(query["channel_binding"]!);
        }

        return builder.ConnectionString;
    }

    private static string NormalizeEnumValue(string value) =>
        string.Concat(value.Split(['-', '_'], StringSplitOptions.RemoveEmptyEntries)
            .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
}
