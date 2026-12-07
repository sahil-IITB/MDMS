using MDMS.Application.Features.Users;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.Users;

public sealed class UserCommandService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager) : IUserCommandService
{
    private const string ZoneAdminRole = "Zone Admin";
    private const string ConsumerRole = "End-user";

    public async Task<bool> UpdateDetailsAsync(
        Guid userId, string name, string? phone, Guid actorId, CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(item => item.Id == userId, cancellationToken);
        if (user is null)
        {
            return false;
        }

        user.DisplayName = name.Trim();
        phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        if (user.PhoneNumber != phone)
        {
            user.PhoneNumber = phone;
            user.PhoneNumberConfirmed = false;
        }

        var meters = await db.Meters.Where(meter => db.CustomerAccounts.Any(account =>
            account.Id == meter.CustomerAccountId && account.ApplicationUserId == userId)).ToListAsync(cancellationToken);
        foreach (var meter in meters)
        {
            meter.CustomerName = user.DisplayName;
        }

        var actorName = await db.Users.Where(item => item.Id == actorId)
            .Select(item => item.DisplayName).SingleAsync(cancellationToken);
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            LogCode = $"LOG-{Guid.NewGuid():N}",
            Timestamp = DateTimeOffset.UtcNow,
            UserId = actorId,
            UserDisplayName = actorName[..Math.Min(actorName.Length, 150)],
            Action = "Edited user",
            Resource = LimitResource($"USR-{user.Id.ToString("N")[..8].ToUpperInvariant()} - {user.DisplayName}"),
            Status = AuditLogStatus.Success
        });

        EnsureSucceeded(await userManager.UpdateAsync(user), "update user details");
        return true;
    }

    public async Task<UserRoleChangeError?> UpdateRoleAsync(
        Guid userId,
        AssignableUserRole role,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users.SingleOrDefaultAsync(
            item => item.Id == userId,
            cancellationToken);
        if (user is null)
        {
            return UserRoleChangeError.UserNotFound;
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        if (currentRoles.Count != 1 ||
            currentRoles[0] is not (ConsumerRole or ZoneAdminRole))
        {
            return UserRoleChangeError.RoleChangeNotAllowed;
        }

        var currentRole = currentRoles[0];
        var targetRole = role switch
        {
            AssignableUserRole.ZoneAdmin => ZoneAdminRole,
            AssignableUserRole.Consumer => ConsumerRole,
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };
        if (currentRole == targetRole)
        {
            return null;
        }

        if (targetRole == ZoneAdminRole &&
            await db.CustomerAccounts.AnyAsync(
                account => account.ApplicationUserId == userId &&
                    db.Meters.Any(meter => meter.CustomerAccountId == account.Id),
                cancellationToken))
        {
            return UserRoleChangeError.ConsumerOwnsMeters;
        }

        if (targetRole == ConsumerRole &&
            await db.Zones.AnyAsync(zone => zone.AssignedAdminId == userId, cancellationToken))
        {
            return UserRoleChangeError.ZoneAdminAssignedToZone;
        }

        if (!await roleManager.RoleExistsAsync(targetRole))
        {
            return UserRoleChangeError.TargetRoleUnavailable;
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);
        EnsureSucceeded(
            await userManager.RemoveFromRoleAsync(user, currentRole),
            "remove the user's current role");
        EnsureSucceeded(
            await userManager.AddToRoleAsync(user, targetRole),
            "assign the requested role");

        var actorName = await db.Users
            .Where(item => item.Id == actorId)
            .Select(item => item.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);
        if (actorName is null)
        {
            throw new InvalidOperationException(
                "The authenticated role-change actor no longer exists.");
        }

        var previousRoleLabel = currentRole == ConsumerRole ? "Consumer" : currentRole;
        var targetRoleLabel = targetRole == ConsumerRole ? "Consumer" : targetRole;
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            LogCode = $"LOG-{Guid.NewGuid():N}",
            Timestamp = DateTimeOffset.UtcNow,
            UserId = actorId,
            UserDisplayName = actorName[..Math.Min(actorName.Length, 150)],
            Action = "Changed user role",
            Resource = LimitResource(
                $"USR-{user.Id.ToString("N")[..8].ToUpperInvariant()} - {user.DisplayName} ({previousRoleLabel} to {targetRoleLabel})"),
            Status = AuditLogStatus.Success
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return null;
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            var errorCodes = string.Join(", ", result.Errors.Select(error => error.Code));
            throw new InvalidOperationException(
                $"Could not {operation}: {errorCodes}");
        }
    }

    private static string LimitResource(string resource)
    {
        return resource[..Math.Min(resource.Length, 160)];
    }
}
