using MDMS.Application.Features.Meters;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MDMS.Infrastructure.Features.Meters;

public sealed class MeterCommandService(ApplicationDbContext db) : IMeterCommandService
{
    public async Task<MeterCommandResult> CreateAsync(
        MeterMutationDto mutation,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var meterNo = mutation.MeterNo.Trim().ToUpperInvariant();
        if (await db.Meters.AnyAsync(
                meter => meter.MeterNumber == meterNo,
                cancellationToken))
        {
            return new MeterCommandResult(null, MeterCommandError.MeterNumberAlreadyExists);
        }

        var zone = await db.Zones.SingleOrDefaultAsync(
            item => item.Id == mutation.ZoneId,
            cancellationToken);
        if (zone is null)
        {
            return new MeterCommandResult(null, MeterCommandError.ZoneNotFound);
        }

        if (zone.Status != ZoneStatus.Active)
        {
            return new MeterCommandResult(null, MeterCommandError.ZoneInactive);
        }

        var consumer = await db.Users.SingleOrDefaultAsync(
            user => user.Id == mutation.OwnerId,
            cancellationToken);
        if (consumer is null)
        {
            return new MeterCommandResult(null, MeterCommandError.ConsumerNotFound);
        }

        if (!consumer.IsActive)
        {
            return new MeterCommandResult(null, MeterCommandError.ConsumerInactive);
        }

        var customerAccount = await db.CustomerAccounts.SingleOrDefaultAsync(
            account => account.ApplicationUserId == consumer.Id,
            cancellationToken);
        if (customerAccount is null)
        {
            return new MeterCommandResult(null, MeterCommandError.ConsumerNotFound);
        }

        if (!customerAccount.IsActive)
        {
            return new MeterCommandResult(null, MeterCommandError.ConsumerInactive);
        }

        if (customerAccount.ZoneId != mutation.ZoneId ||
            !await HasConsumerRoleAsync(consumer.Id, cancellationToken))
        {
            return new MeterCommandResult(
                null,
                MeterCommandError.ConsumerMustBelongToSelectedZone);
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);
        var meter = new Meter
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = customerAccount.Id,
            MeterNumber = meterNo,
            Address = mutation.Address.Trim(),
            Status = MeterStatus.Active,
            IsActive = true,
            InstalledOn = mutation.InstalledOn,
            Tariff = mutation.Tariff.Trim()
        };
        db.Meters.Add(meter);
        db.AuditLogs.Add(await CreateAuditLogAsync(
            actorId,
            "Created meter",
            meter.MeterNumber,
            cancellationToken));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsMeterNumberConflict(exception))
        {
            return new MeterCommandResult(
                null,
                MeterCommandError.MeterNumberAlreadyExists);
        }

        await transaction.CommitAsync(cancellationToken);
        return new MeterCommandResult(
            await GetRequiredMeterDtoAsync(meter.Id, cancellationToken),
            null);
    }

    public async Task<MeterCommandResult> UpdateAsync(
        Guid meterId,
        MeterUpdateDto mutation,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var meter = await db.Meters.SingleOrDefaultAsync(
            item => item.Id == meterId,
            cancellationToken);
        if (meter is null)
        {
            return new MeterCommandResult(null, MeterCommandError.MeterNotFound);
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);
        meter.Address = mutation.Address.Trim();
        meter.Tariff = mutation.Tariff.Trim();
        db.AuditLogs.Add(await CreateAuditLogAsync(
            actorId,
            "Updated meter",
            meter.MeterNumber,
            cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new MeterCommandResult(
            await GetRequiredMeterDtoAsync(meter.Id, cancellationToken),
            null);
    }

    private Task<bool> HasConsumerRoleAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return (
                from userRole in db.UserRoles
                join role in db.Roles on userRole.RoleId equals role.Id
                where userRole.UserId == userId && role.Name == "End-user"
                select userRole.UserId)
            .AnyAsync(cancellationToken);
    }

    private async Task<AuditLog> CreateAuditLogAsync(
        Guid actorId,
        string action,
        string meterNo,
        CancellationToken cancellationToken)
    {
        var actorName = await db.Users
            .Where(user => user.Id == actorId)
            .Select(user => user.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);
        if (actorName is null)
        {
            throw new InvalidOperationException(
                "The authenticated meter-change actor no longer exists.");
        }

        return new AuditLog
        {
            Id = Guid.NewGuid(),
            LogCode = $"LOG-{Guid.NewGuid():N}",
            Timestamp = DateTimeOffset.UtcNow,
            UserId = actorId,
            UserDisplayName = actorName[..Math.Min(actorName.Length, 150)],
            Action = action,
            Resource = meterNo[..Math.Min(meterNo.Length, 160)],
            Status = AuditLogStatus.Success
        };
    }

    private async Task<MeterDto> GetRequiredMeterDtoAsync(
        Guid meterId,
        CancellationToken cancellationToken)
    {
        var meterDto = await (
                from persistedMeter in db.Meters.AsNoTracking()
                join account in db.CustomerAccounts.AsNoTracking()
                    on persistedMeter.CustomerAccountId equals (Guid?)account.Id
                join owner in db.Users.AsNoTracking()
                    on account.ApplicationUserId equals owner.Id
                where persistedMeter.Id == meterId
                select new MeterDto(
                    persistedMeter.Id,
                    persistedMeter.MeterNumber,
                    account.ApplicationUserId,
                    owner.DisplayName,
                    account.ZoneId,
                    db.Zones.Where(zone => zone.Id == account.ZoneId)
                        .Select(zone => zone.Name)
                        .FirstOrDefault(),
                    persistedMeter.Status.ToString(),
                    persistedMeter.Address,
                    persistedMeter.InstalledOn,
                    persistedMeter.Tariff,
                    null,
                    null))
            .SingleOrDefaultAsync(cancellationToken);
        if (meterDto is null)
        {
            throw new InvalidOperationException(
                $"Meter {meterId} was saved but could not be loaded.");
        }

        var readings = db.MeterReadings
            .Where(reading => reading.MeterId == meterId)
            .Select(reading => new LatestReading(
                reading.RecordedAt,
                reading.ReadingKwh));
        var latestReading = db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite"
            ? (await readings.ToListAsync(cancellationToken))
                .OrderByDescending(reading => reading.RecordedAt)
                .FirstOrDefault()
            : await readings
                .OrderByDescending(reading => reading.RecordedAt)
                .FirstOrDefaultAsync(cancellationToken);

        return meterDto with
        {
            LastReading = latestReading?.RecordedAt,
            LastReadingKwh = latestReading?.ReadingKwh
        };
    }

    private sealed record LatestReading(DateTimeOffset RecordedAt, decimal ReadingKwh);

    private static bool IsMeterNumberConflict(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Meters_MeterNumber"
        };
    }
}
