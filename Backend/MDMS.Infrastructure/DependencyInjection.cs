using MDMS.Application.Features.EndUser;
using MDMS.Application.Features.Auth;
using MDMS.Application.Features.Zones;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using MDMS.Infrastructure.Services;
using Microsoft.Extensions.Caching.Memory;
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
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? configuration["DATABASE_URL"]
            ?? throw new InvalidOperationException(
                "Database connection is not configured. Set ConnectionStrings:DefaultConnection or provide DATABASE_URL.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(NormalizeConnectionString(connectionString)));

        services.AddMemoryCache();
        services.AddScoped<IAuthService, IdentityAuthService>();
        services.AddScoped<EndUserService>();
        services.AddScoped<IEndUserService>(serviceProvider =>
            new CachedEndUserService(
                serviceProvider.GetRequiredService<EndUserService>(),
                serviceProvider.GetRequiredService<IMemoryCache>()));
        services.AddScoped<IZoneAdminService, ZoneAdminService>();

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
