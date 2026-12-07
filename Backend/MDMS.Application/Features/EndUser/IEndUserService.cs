using MDMS.Domain.Enums;

namespace MDMS.Application.Features.EndUser;

public interface IEndUserService
{
    Task<DashboardSummaryDto?> GetDashboardAsync(Guid applicationUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ConsumptionPointDto>?> GetConsumptionAsync(
        Guid applicationUserId,
        ConsumptionRange range,
        CancellationToken cancellationToken);

    Task<PagedResult<MeterReadingDto>?> GetMeterReadingsAsync(
        Guid applicationUserId,
        DateOnly? startDate,
        DateOnly? endDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? sort = null,
        bool descending = true);

    Task<PagedResult<BillDto>?> GetBillsAsync(
        Guid applicationUserId,
        BillStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? sort = null,
        bool descending = true);

    Task<BillDto?> GetBillAsync(Guid applicationUserId, Guid billId, CancellationToken cancellationToken);

    Task<IReadOnlyList<BillDailyReadingDto>?> GetBillReadingsAsync(
        Guid applicationUserId,
        Guid billId,
        CancellationToken cancellationToken);

    Task<PagedResult<PaymentDto>?> GetPaymentsAsync(
        Guid applicationUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<PagedResult<EndUserNotificationDto>?> GetNotificationsAsync(
        Guid applicationUserId,
        bool unreadOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? search = null,
        bool descending = true);

    Task<bool?> MarkNotificationReadAsync(
        Guid applicationUserId,
        Guid notificationId,
        CancellationToken cancellationToken);

    Task<int?> MarkAllNotificationsReadAsync(Guid applicationUserId, CancellationToken cancellationToken);
}
