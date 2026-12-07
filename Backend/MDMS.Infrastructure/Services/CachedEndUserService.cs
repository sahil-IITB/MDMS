using System.Globalization;
using MDMS.Application.Features.EndUser;
using MDMS.Domain.Enums;
using Microsoft.Extensions.Caching.Memory;

namespace MDMS.Infrastructure.Services;

public sealed class CachedEndUserService(
    IEndUserService inner,
    IMemoryCache cache) : IEndUserService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public Task<DashboardSummaryDto?> GetDashboardAsync(
        Guid applicationUserId,
        CancellationToken cancellationToken) =>
        GetCachedAsync(
            CacheKey(applicationUserId, "dashboard"),
            () => inner.GetDashboardAsync(applicationUserId, cancellationToken),
            cancellationToken);

    public Task<IReadOnlyList<ConsumptionPointDto>?> GetConsumptionAsync(
        Guid applicationUserId,
        ConsumptionRange range,
        CancellationToken cancellationToken) =>
        GetCachedAsync(
            CacheKey(applicationUserId, $"consumption:{range}"),
            () => inner.GetConsumptionAsync(applicationUserId, range, cancellationToken),
            cancellationToken);

    public Task<PagedResult<MeterReadingDto>?> GetMeterReadingsAsync(
        Guid applicationUserId,
        DateOnly? startDate,
        DateOnly? endDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? sort = null,
        bool descending = true)
    {
        var start = startDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "all";
        var end = endDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "all";
        var key = CacheKey(applicationUserId, $"meter-readings:{start}:{end}:{page}:{pageSize}:{sort}:{descending}");
        return GetCachedAsync(
            key,
            () => inner.GetMeterReadingsAsync(
                applicationUserId,
                startDate,
                endDate,
                page,
                pageSize,
                cancellationToken, sort, descending),
            cancellationToken);
    }

    public Task<PagedResult<BillDto>?> GetBillsAsync(
        Guid applicationUserId,
        BillStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? sort = null,
        bool descending = true)
    {
        var normalizedSearch = search?.Trim().ToUpperInvariant() ?? string.Empty;
        var key = CacheKey(
            applicationUserId,
            $"bills:{status?.ToString() ?? "all"}:{normalizedSearch}:{page}:{pageSize}:{sort}:{descending}");
        return GetCachedAsync(
            key,
            () => inner.GetBillsAsync(applicationUserId, status, search, page, pageSize, cancellationToken, sort, descending),
            cancellationToken);
    }

    public Task<BillDto?> GetBillAsync(
        Guid applicationUserId,
        Guid billId,
        CancellationToken cancellationToken) =>
        GetCachedAsync(
            CacheKey(applicationUserId, $"bill:{billId:N}"),
            () => inner.GetBillAsync(applicationUserId, billId, cancellationToken),
            cancellationToken);

    public Task<IReadOnlyList<BillDailyReadingDto>?> GetBillReadingsAsync(
        Guid applicationUserId,
        Guid billId,
        CancellationToken cancellationToken) =>
        GetCachedAsync(
            CacheKey(applicationUserId, $"bill-readings:{billId:N}"),
            () => inner.GetBillReadingsAsync(applicationUserId, billId, cancellationToken),
            cancellationToken);

    public Task<PagedResult<PaymentDto>?> GetPaymentsAsync(
        Guid applicationUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        GetCachedAsync(
            CacheKey(applicationUserId, $"payments:{page}:{pageSize}"),
            () => inner.GetPaymentsAsync(applicationUserId, page, pageSize, cancellationToken),
            cancellationToken);

    public Task<PagedResult<EndUserNotificationDto>?> GetNotificationsAsync(
        Guid applicationUserId,
        bool unreadOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? search = null,
        bool descending = true)
    {
        // Changing the version gives future reads a new cache key and makes older notification entries unreachable.
        var version = GetNotificationCacheVersion(applicationUserId);
        return GetCachedAsync(
            CacheKey(applicationUserId, $"notifications:{version}:{unreadOnly}:{page}:{pageSize}:{search?.Trim().ToLowerInvariant()}:{descending}"),
            () => inner.GetNotificationsAsync(applicationUserId, unreadOnly, page, pageSize, cancellationToken, search, descending),
            cancellationToken);
    }

    public async Task<bool?> MarkNotificationReadAsync(
        Guid applicationUserId,
        Guid notificationId,
        CancellationToken cancellationToken)
    {
        InvalidateNotifications(applicationUserId);
        var result = await inner.MarkNotificationReadAsync(applicationUserId, notificationId, cancellationToken);
        if (result == true)
        {
            InvalidateNotifications(applicationUserId);
        }

        return result;
    }

    public async Task<int?> MarkAllNotificationsReadAsync(
        Guid applicationUserId,
        CancellationToken cancellationToken)
    {
        InvalidateNotifications(applicationUserId);
        var result = await inner.MarkAllNotificationsReadAsync(applicationUserId, cancellationToken);
        if (result > 0)
        {
            InvalidateNotifications(applicationUserId);
        }

        return result;
    }

    private async Task<T?> GetCachedAsync<T>(
        string key,
        Func<Task<T?>> factory,
        CancellationToken cancellationToken)
        where T : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (cache.TryGetValue(key, out T? cached))
        {
            return cached;
        }

        var value = await factory();
        if (value is not null)
        {
            cache.Set(key, value, CacheDuration);
        }

        return value;
    }

    private static string CacheKey(Guid applicationUserId, string query) =>
        $"end-user:{applicationUserId:N}:{query}";

    private string GetNotificationCacheVersion(Guid applicationUserId)
    {
        var versionKey = CacheKey(applicationUserId, "notifications:version");
        if (cache.TryGetValue(versionKey, out Guid version))
        {
            return version.ToString("N");
        }

        version = Guid.NewGuid();
        cache.Set(versionKey, version, CacheDuration);
        return version.ToString("N");
    }

    private void InvalidateNotifications(Guid applicationUserId)
    {
        cache.Set(
            CacheKey(applicationUserId, "notifications:version"),
            Guid.NewGuid(),
            CacheDuration);
    }
}
