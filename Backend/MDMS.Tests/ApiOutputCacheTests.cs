using System.Security.Claims;
using MDMS.API.Caching;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Xunit;

namespace MDMS.Tests;

public sealed class ApiOutputCacheTests
{
    [Fact]
    public async Task ApiGetVariesByUserAndRoleAndExpiresAfterFifteenMinutes()
    {
        var policy = new ApiOutputCachePolicy();
        var firstUser = CreateCacheContext(
            "/api/end-user/dashboard",
            CreateUser("user-1", "End-user"));
        var secondUser = CreateCacheContext(
            "/api/end-user/dashboard",
            CreateUser("user-2", "End-user"));
        var changedRole = CreateCacheContext(
            "/api/end-user/dashboard",
            CreateUser("user-1", "Zone Admin"));

        await policy.CacheRequestAsync(firstUser, CancellationToken.None);
        await policy.CacheRequestAsync(secondUser, CancellationToken.None);
        await policy.CacheRequestAsync(changedRole, CancellationToken.None);

        Assert.True(firstUser.EnableOutputCaching);
        Assert.Equal("user-1:End-user", firstUser.CacheVaryByRules.VaryByValues["mdms-user"]);
        Assert.NotEqual(
            firstUser.CacheVaryByRules.VaryByValues["mdms-user"],
            secondUser.CacheVaryByRules.VaryByValues["mdms-user"]);
        Assert.NotEqual(
            firstUser.CacheVaryByRules.VaryByValues["mdms-user"],
            changedRole.CacheVaryByRules.VaryByValues["mdms-user"]);
        Assert.Equal("*", firstUser.CacheVaryByRules.QueryKeys.ToString());
        Assert.Equal(TimeSpan.FromMinutes(15), firstUser.ResponseExpirationTimeSpan);
        Assert.Contains(ApiOutputCachePolicy.CacheTag, firstUser.Tags);
    }

    [Theory]
    [InlineData("/api/auth/me", "GET")]
    [InlineData("/api/end-user/dashboard", "POST")]
    [InlineData("/health", "GET")]
    public async Task NonApiReadsAndAuthenticationEndpointsAreNotCached(string path, string method)
    {
        var context = CreateCacheContext(path, CreateUser("user-1", "End-user"));
        context.HttpContext.Request.Method = method;

        await new ApiOutputCachePolicy().CacheRequestAsync(context, CancellationToken.None);

        Assert.False(context.EnableOutputCaching);
        Assert.False(context.AllowCacheLookup);
        Assert.False(context.AllowCacheStorage);
    }

    [Fact]
    public async Task AuthenticatedRequestWithoutIdentityIdIsNotCached()
    {
        var context = CreateCacheContext(
            "/api/end-user/dashboard",
            new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Role, "End-user")],
                "test")));

        await new ApiOutputCachePolicy().CacheRequestAsync(context, CancellationToken.None);

        Assert.False(context.EnableOutputCaching);
    }

    [Fact]
    public async Task ResponseSettingCookieIsNotStored()
    {
        var context = CreateCacheContext(
            "/api/end-user/dashboard",
            CreateUser("user-1", "End-user"));
        context.HttpContext.Response.Headers.SetCookie = "session=value";
        var policy = new ApiOutputCachePolicy();
        await policy.CacheRequestAsync(context, CancellationToken.None);

        await policy.ServeResponseAsync(context, CancellationToken.None);

        Assert.False(context.AllowCacheStorage);
    }

    [Fact]
    public async Task SuccessfulApiMutationEvictsTheApiTag()
    {
        var store = new RecordingOutputCacheStore();
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Put;
        context.Request.Path = "/api/zone/settings";
        var middleware = new ApiOutputCacheInvalidationMiddleware(
            _ => Task.CompletedTask,
            store);

        await middleware.InvokeAsync(context);

        Assert.Equal(ApiOutputCachePolicy.CacheTag, store.EvictedTag);
    }

    [Fact]
    public async Task FailedApiMutationDoesNotEvictTheApiTag()
    {
        var store = new RecordingOutputCacheStore();
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Put;
        context.Request.Path = "/api/zone/settings";
        var middleware = new ApiOutputCacheInvalidationMiddleware(
            httpContext =>
            {
                httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                return Task.CompletedTask;
            },
            store);

        await middleware.InvokeAsync(context);

        Assert.Null(store.EvictedTag);
    }

    private static OutputCacheContext CreateCacheContext(string path, ClaimsPrincipal user)
    {
        var context = new OutputCacheContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = user
            }
        };
        context.HttpContext.Request.Method = HttpMethods.Get;
        context.HttpContext.Request.Path = path;
        return context;
    }

    private static ClaimsPrincipal CreateUser(string userId, string role) =>
        new(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Role, role)
        ], "test"));

    private sealed class RecordingOutputCacheStore : IOutputCacheStore
    {
        public string? EvictedTag { get; private set; }

        public ValueTask<byte[]?> GetAsync(string key, CancellationToken cancellationToken) =>
            ValueTask.FromResult<byte[]?>(null);

        public ValueTask SetAsync(
            string key,
            byte[] value,
            string[]? tags,
            TimeSpan validFor,
            CancellationToken cancellationToken) =>
            ValueTask.CompletedTask;

        public ValueTask EvictByTagAsync(string tag, CancellationToken cancellationToken)
        {
            EvictedTag = tag;
            return ValueTask.CompletedTask;
        }
    }
}
