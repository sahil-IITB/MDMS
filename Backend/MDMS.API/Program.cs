using MDMS.API.Caching;
using MDMS.API.Development;
using MDMS.Application.Features.Auth;
using MDMS.Infrastructure;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using MDMS.API.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using Resend;

var builder = WebApplication.CreateBuilder(args);
var isDevelopmentSeedCommand =
    args.Contains("--seed-development-data", StringComparer.OrdinalIgnoreCase);

builder.Services.AddControllersWithViews();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOutputCache(options =>
    options.AddBasePolicy(
        policy => policy.AddPolicy<ApiOutputCachePolicy>(),
        excludeDefaultPolicy: true));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
    options.TokenLifespan = TimeSpan.FromHours(1));
builder.Services.AddResend(options =>
    options.ApiToken = builder.Configuration["Email:Resend:ApiKey"] ?? string.Empty);
builder.Services.AddScoped<IPasswordResetEmailSender, ResendPasswordResetEmailSender>();

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "MDMS.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.None;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = "MDMS.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.None;
});

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? ["http://localhost:5173"];

builder.Services.AddCors(options => options.AddPolicy("ReactFrontend", policy =>
    policy.WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

builder.Services.AddAuthorization();

var app = builder.Build();

if (isDevelopmentSeedCommand)
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Development seed data can only be applied when ASP.NET Core is running in Development.");
    }

    var credentialsCsvPath = GetArgumentValue(args, "--credentials-csv")?.Trim();
    if (string.IsNullOrWhiteSpace(credentialsCsvPath))
    {
        throw new InvalidOperationException(
            "Pass --credentials-csv with a path outside the repository to save generated development passwords.");
    }

    credentialsCsvPath = Path.GetFullPath(credentialsCsvPath);
    if (File.Exists(credentialsCsvPath))
    {
        throw new InvalidOperationException(
            "The credentials CSV already exists. Choose a new path; existing credential files are never overwritten.");
    }

    Directory.CreateDirectory(Path.GetDirectoryName(credentialsCsvPath)!);

    await using (var scope = app.Services.CreateAsyncScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
    }

    var credentials = await DevelopmentDataSeeder.SeedAsync(app.Services, hourlyReadings: args.Contains("--hourly-readings"));
    await DevelopmentSeedCredentialCsv.WriteAsync(credentialsCsvPath, credentials);
    return;
}

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    await DevelopmentIdentitySeeder.SeedAsync(
        app.Services,
        app.Configuration,
        app.Logger);
}

if (builder.Configuration["RENDER"] == "true")
{
    // Render terminates TLS at its edge and forwards the original scheme.
    var forwardedHeaders = new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedProto
    };
    forwardedHeaders.KnownIPNetworks.Clear();
    forwardedHeaders.KnownProxies.Clear();
    app.UseForwardedHeaders(forwardedHeaders);
}

if (!app.Configuration.GetValue<bool>("LocalCompose:Http")) app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("ReactFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.UseOutputCache();
app.UseMiddleware<ApiOutputCacheInvalidationMiddleware>();

app.MapControllers();
app.MapGet("/health", () => Results.Ok());

app.Run();

static string? GetArgumentValue(string[] arguments, string optionName)
{
    var inlinePrefix = $"{optionName}=";
    for (var index = 0; index < arguments.Length; index++)
    {
        if (arguments[index].StartsWith(inlinePrefix, StringComparison.OrdinalIgnoreCase))
        {
            return arguments[index][inlinePrefix.Length..];
        }

        if (string.Equals(arguments[index], optionName, StringComparison.OrdinalIgnoreCase))
        {
            return index + 1 < arguments.Length ? arguments[index + 1] : null;
        }
    }

    return null;
}
