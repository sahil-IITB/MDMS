using Microsoft.AspNetCore.OutputCaching;

namespace MDMS.API.Caching;

public sealed class ApiOutputCacheInvalidationMiddleware(
    RequestDelegate next,
    IOutputCacheStore outputCacheStore)
{
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);

        if (!IsSuccessfulApiMutation(context))
        {
            return;
        }

        await outputCacheStore.EvictByTagAsync(
            ApiOutputCachePolicy.CacheTag,
            CancellationToken.None);
    }

    private static bool IsSuccessfulApiMutation(HttpContext context)
    {
        var request = context.Request;
        if (!request.Path.StartsWithSegments("/api") ||
            request.Path.StartsWithSegments("/api/auth") ||
            context.Response.StatusCode is < StatusCodes.Status200OK or
                >= StatusCodes.Status300MultipleChoices)
        {
            return false;
        }

        return HttpMethods.IsPost(request.Method) ||
            HttpMethods.IsPut(request.Method) ||
            HttpMethods.IsPatch(request.Method) ||
            HttpMethods.IsDelete(request.Method);
    }
}
