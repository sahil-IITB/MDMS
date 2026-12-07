using MDMS.Application.Features.Auth;
using Microsoft.AspNetCore.Identity;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.Zones;

public sealed class ZoneCommandService(
    ApplicationDbContext db,
    IZoneQueryService zoneQueryService,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    IPasswordResetEmailSender emailSender) : IZoneCommandService
{
    public async Task<ZoneCommandResult> CreateAsync(
        ZoneMutationDto mutation,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var createAdmin = mutation.AdminId == Guid.Empty;
        ApplicationUser admin;
        string? initialPassword = null;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (createAdmin)
        {
            if (string.IsNullOrWhiteSpace(mutation.AdminName) || string.IsNullOrWhiteSpace(mutation.AdminEmail))
            {
                return new ZoneCommandResult(null, ZoneCommandError.AdminCreationFailed);
            }

            var email = mutation.AdminEmail.Trim();
            if (await userManager.FindByEmailAsync(email) is not null)
            {
                return new ZoneCommandResult(null, ZoneCommandError.AdminEmailInUse);
            }
            if (!await roleManager.RoleExistsAsync("Zone Admin") &&
                !(await roleManager.CreateAsync(new IdentityRole<Guid>("Zone Admin"))).Succeeded)
            {
                return new ZoneCommandResult(null, ZoneCommandError.AdminCreationFailed);
            }

            admin = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                DisplayName = mutation.AdminName.Trim()
            };
            initialPassword = $"Aa1!{Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16))}";
            var create = await userManager.CreateAsync(admin, initialPassword);
            if (!create.Succeeded)
            {
                return new ZoneCommandResult(null, create.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName")
                    ? ZoneCommandError.AdminEmailInUse : ZoneCommandError.AdminCreationFailed);
            }
            if (!(await userManager.AddToRoleAsync(admin, "Zone Admin")).Succeeded)
            {
                return new ZoneCommandResult(null, ZoneCommandError.AdminCreationFailed);
            }
            db.AuditLogs.Add(await CreateAuditLogAsync(actorId, "Created zone admin", admin.DisplayName, cancellationToken));
        }
        else
        {
            var adminCheck = await ValidateAdminAsync(mutation.AdminId, null, cancellationToken);
            if (adminCheck.Error.HasValue)
            {
                return new ZoneCommandResult(null, adminCheck.Error);
            }
            admin = adminCheck.Admin!;
        }

        var zoneCode = await GetNextZoneCodeAsync(cancellationToken);
        var zone = new Zone
        {
            Id = Guid.NewGuid(),
            ZoneCode = zoneCode,
            Name = mutation.Name.Trim(),
            Code = zoneCode,
            Location = mutation.Location.Trim(),
            Latitude = mutation.Latitude,
            Longitude = mutation.Longitude,
            Region = mutation.Location.Trim(),
            Pincode = mutation.Pincode.Trim(),
            Description = mutation.Description.Trim(),
            AdministratorUserId = admin.Id,
            AssignedAdminId = admin.Id,
            Status = ZoneStatus.Active,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Zones.Add(zone);
        db.AuditLogs.Add(await CreateAuditLogAsync(
            actorId,
            "Created zone",
            $"{zone.ZoneCode} - {zone.Name}",
            cancellationToken));
        await db.SaveChangesAsync(cancellationToken);

        admin.ZoneId = zone.Id;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var dto = await GetRequiredZoneDtoAsync(zone.Id, cancellationToken);
        if (initialPassword is not null)
        {
            try
            {
                await emailSender.SendCredentialsAsync(admin.Email!, initialPassword);
                dto = dto with { CredentialsSent = true };
            }
            catch (Exception)
            {
                dto = dto with { CredentialsSent = false };
            }
        }

        return new ZoneCommandResult(dto, null);
    }

    public async Task<ZoneCommandResult> UpdateAsync(
        Guid zoneId,
        ZoneMutationDto mutation,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var zone = await db.Zones.SingleOrDefaultAsync(
            item => item.Id == zoneId,
            cancellationToken);
        if (zone is null)
        {
            return new ZoneCommandResult(null, ZoneCommandError.ZoneNotFound);
        }

        var adminCheck = await ValidateAdminAsync(
            mutation.AdminId,
            zoneId,
            cancellationToken);
        if (adminCheck.Error.HasValue)
        {
            return new ZoneCommandResult(null, adminCheck.Error);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (zone.AssignedAdminId != mutation.AdminId)
        {
            var previousAdmin = await db.Users.SingleOrDefaultAsync(
                user => user.Id == zone.AssignedAdminId,
                cancellationToken);
            if (previousAdmin is not null && previousAdmin.ZoneId == zone.Id)
            {
                previousAdmin.ZoneId = null;
            }

            adminCheck.Admin!.ZoneId = zone.Id;
            zone.AssignedAdminId = mutation.AdminId;
            zone.AdministratorUserId = mutation.AdminId;
        }

        zone.Name = mutation.Name.Trim();
        zone.Location = mutation.Location.Trim();
        zone.Pincode = mutation.Pincode.Trim();
        zone.Description = mutation.Description.Trim();
        zone.Latitude = mutation.Latitude;
        zone.Longitude = mutation.Longitude;

        db.AuditLogs.Add(await CreateAuditLogAsync(
            actorId,
            "Updated zone",
            $"{zone.ZoneCode} - {zone.Name}",
            cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new ZoneCommandResult(
            await GetRequiredZoneDtoAsync(zone.Id, cancellationToken),
            null);
    }

    public async Task<ZoneCommandResult> UpdateStatusAsync(
        Guid zoneId,
        ZoneStatus status,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        var zone = await db.Zones.SingleOrDefaultAsync(
            item => item.Id == zoneId,
            cancellationToken);
        if (zone is null)
        {
            return new ZoneCommandResult(null, ZoneCommandError.ZoneNotFound);
        }

        if (zone.Status != status)
        {
            await using var transaction =
                await db.Database.BeginTransactionAsync(cancellationToken);
            zone.Status = status;
            db.AuditLogs.Add(await CreateAuditLogAsync(
                actorId,
                "Changed zone status",
                $"{zone.ZoneCode} - {zone.Name}",
                cancellationToken));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return new ZoneCommandResult(
            await GetRequiredZoneDtoAsync(zone.Id, cancellationToken),
            null);
    }

    private async Task<(ApplicationUser? Admin, ZoneCommandError? Error)> ValidateAdminAsync(
        Guid adminId,
        Guid? zoneId,
        CancellationToken cancellationToken)
    {
        var admin = await db.Users.SingleOrDefaultAsync(
            user => user.Id == adminId,
            cancellationToken);
        if (admin is null)
        {
            return (null, ZoneCommandError.AdminNotFound);
        }

        if (!admin.IsActive)
        {
            return (null, ZoneCommandError.AdminInactive);
        }

        var hasZoneAdminRole = await (
                from userRole in db.UserRoles
                join role in db.Roles on userRole.RoleId equals role.Id
                where userRole.UserId == adminId && role.Name == "Zone Admin"
                select userRole.UserId)
            .AnyAsync(cancellationToken);
        if (!hasZoneAdminRole)
        {
            return (null, ZoneCommandError.AdminMustHaveZoneAdminRole);
        }

        var alreadyAssigned = await db.Zones.AnyAsync(
            zone => zone.AssignedAdminId == adminId &&
                (!zoneId.HasValue || zone.Id != zoneId.Value),
            cancellationToken);
        return alreadyAssigned
            ? (null, ZoneCommandError.AdminAlreadyAssigned)
            : (admin, null);
    }

    private async Task<string> GetNextZoneCodeAsync(CancellationToken cancellationToken)
    {
        var codes = await db.Zones
            .Select(zone => zone.ZoneCode)
            .ToListAsync(cancellationToken);
        var highest = codes
            .Select(code =>
                code.StartsWith("ZN-", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(code.AsSpan(3), out var number)
                    ? number
                    : 0)
            .DefaultIfEmpty()
            .Max();
        return $"ZN-{highest + 1:000}";
    }

    private async Task<AuditLog> CreateAuditLogAsync(
        Guid actorId,
        string action,
        string resource,
        CancellationToken cancellationToken)
    {
        var actorName = await db.Users
            .Where(user => user.Id == actorId)
            .Select(user => user.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);
        if (actorName is null)
        {
            throw new InvalidOperationException(
                "The authenticated zone-change actor no longer exists.");
        }

        return new AuditLog
        {
            Id = Guid.NewGuid(),
            LogCode = $"LOG-{Guid.NewGuid():N}",
            Timestamp = DateTimeOffset.UtcNow,
            UserId = actorId,
            UserDisplayName = actorName,
            Action = action,
            Resource = resource,
            Status = AuditLogStatus.Success
        };
    }

    private async Task<ZoneDto> GetRequiredZoneDtoAsync(
        Guid zoneId,
        CancellationToken cancellationToken)
    {
        return await zoneQueryService.GetZoneByIdAsync(zoneId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Zone {zoneId} was saved but could not be loaded.");
    }
}
