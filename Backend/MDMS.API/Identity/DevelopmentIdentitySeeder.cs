using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace MDMS.API.Identity;

internal static class DevelopmentIdentitySeeder
{
    private static readonly HashSet<string> AllowedRoles =
    [
        "End-user",
        "Zone Admin",
        "Enterprise Admin"
    ];

    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        ILogger logger)
    {
        var email = configuration["Auth:DevelopmentUser:Email"]?.Trim();
        var password = configuration["Auth:DevelopmentUser:Password"];
        var displayName = configuration["Auth:DevelopmentUser:DisplayName"]?.Trim();
        var role = configuration["Auth:DevelopmentUser:Role"]?.Trim();

        var configuredValues = new[] { email, password, displayName, role };
        if (configuredValues.All(string.IsNullOrWhiteSpace))
        {
            logger.LogInformation(
                "Development account bootstrap is skipped because no Auth:DevelopmentUser settings are configured.");
            return;
        }

        if (configuredValues.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException(
                "Configure Email, Password, DisplayName, and Role for Auth:DevelopmentUser in local User Secrets.");
        }

        if (!AllowedRoles.Contains(role!))
        {
            throw new InvalidOperationException(
                "Auth:DevelopmentUser:Role must be End-user, Zone Admin, or Enterprise Admin.");
        }

        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        var existingRole = await roleManager.FindByNameAsync(role!);
        if (existingRole is null)
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(role!));
            EnsureSucceeded(roleResult, "create the development role");
        }

        var user = await userManager.FindByEmailAsync(email!);
        var isNewUser = user is null;
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = displayName!,
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(user, password!);
            EnsureSucceeded(createResult, "create the development account");
            logger.LogInformation(
                "Created the configured development account {Email} with role {Role}.",
                email,
                role);
        }
        else if (!user.IsActive)
        {
            throw new InvalidOperationException(
                "The configured development account exists but is inactive. Reactivate it through an approved account-management flow.");
        }

        var userRoles = await userManager.GetRolesAsync(user);
        if (userRoles.Count == 0)
        {
            var addRoleResult = await userManager.AddToRoleAsync(user, role!);
            EnsureSucceeded(addRoleResult, "assign the development role");
        }
        else if (!userRoles.Contains(role, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                "The configured development account already has a different role. Choose a new development email or correct the role assignment.");
        }

        if (role == "End-user")
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await DevelopmentEndUserSeeder.SeedAsync(dbContext, user);
        }
        else if (role == "Zone Admin")
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await DevelopmentZoneAdminSeeder.SeedAsync(dbContext, user);
        }

        if (!isNewUser)
        {
            logger.LogInformation(
                "The configured development account {Email} already exists; its password was left unchanged.",
                email);
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join("; ", result.Errors.Select(error => error.Description));
        throw new InvalidOperationException($"Could not {operation}: {errors}");
    }
}
