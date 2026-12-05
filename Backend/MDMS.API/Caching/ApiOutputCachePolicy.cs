using System.Security.Claims;
using Microsoft.AspNetCore.OutputCaching;

namespace MDMS.API.Caching;

public sealed class ApiOutputCachePolicy : IOutputCachePolicy
{
    public const string CacheTag = "mdms-api";

    public ValueTask CacheRequestAsync(
        OutputCacheContext context,
        CancellationToken cancellationToken)
    {
        var request = context.HttpContext.Request;
        var path = request.Path;
        var isApiRead = path.StartsWithSegments("/api") &&
            !path.StartsWithSegments("/api/auth") &&
            HttpMethods.IsGet(request.Method);

        var user = context.HttpContext.User;
        var isAuthenticated = user.Identity?.IsAuthenticated == true;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (isAuthenticated && string.IsNullOrWhiteSpace(userId))
        {
            isApiRead = false;
        }

        context.EnableOutputCaching = isApiRead;
        context.AllowCacheLookup = isApiRead;
        context.AllowCacheStorage = isApiRead;
        context.AllowLocking = true;

        if (isApiRead)
        {
            context.ResponseExpirationTimeSpan = TimeSpan.FromMinutes(15);
            var roles = string.Join(
                ',',
                user.FindAll(ClaimTypes.Role)
                    .Select(claim => claim.Value)
                    .Order(StringComparer.Ordinal));
            context.CacheVaryByRules.VaryByValues["mdms-user"] =
                isAuthenticated ? $"{userId}:{roles}" : "anonymous";
            context.CacheVaryByRules.QueryKeys = "*";
            context.Tags.Add(CacheTag);
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask ServeFromCacheAsync(
        OutputCacheContext context,
        CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;

    public ValueTask ServeResponseAsync(
        OutputCacheContext context,
        CancellationToken cancellationToken)
    {
        var response = context.HttpContext.Response;
        if (response.StatusCode != StatusCodes.Status200OK ||
            response.Headers.ContainsKey("Set-Cookie") ||
            response.Headers.CacheControl
                .ToString()
                .Contains("no-store", StringComparison.OrdinalIgnoreCase))
        {
            context.AllowCacheStorage = false;
        }

        return ValueTask.CompletedTask;
    }
}
