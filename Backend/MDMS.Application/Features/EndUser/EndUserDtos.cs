namespace MDMS.Application.Features.EndUser;

public sealed record DashboardSummaryDto(
    string UserName,
    string ZoneName,
    string MeterNumber,
    DateTimeOffset? LastSynced,
    decimal CurrentConsumptionKwh,
    decimal CurrentMonthBill,
    DateOnly? BillDueDate,
    decimal OutstandingBalance,
    decimal LastPaymentAmount,
    DateOnly? LastPaymentDate);

public sealed record ConsumptionPointDto(string Label, decimal Current, decimal Previous);

public sealed record BillDto(
    Guid Id,
    string Month,
    string MonthLabel,
    decimal Amount,
    DateOnly DueDate,
    string Status,
    string? MeterNumber = null,
    decimal? ConsumptionKwh = null);

public sealed record BillDailyReadingDto(
    Guid Id,
    DateOnly Date,
    decimal Reading,
    decimal Consumption,
    decimal Cost);

public sealed record MeterReadingDto(
    Guid Id,
    string MeterNumber,
    DateOnly Date,
    decimal Reading,
    decimal Difference,
    string Notes);

public sealed record PaymentDto(
    Guid Id,
    Guid BillId,
    string BillMonthLabel,
    DateOnly BillingMonth,
    DateTimeOffset PaymentDate,
    decimal Amount,
    string Method,
    string TransactionId,
    string Status);

public sealed record EndUserNotificationDto(
    Guid Id,
    string Type,
    string Title,
    string Message,
    DateTimeOffset CreatedAt,
    bool IsRead,
    string? ActionLabel,
    string? ActionTo);

public sealed record PagedResult<T>(
    int First,
    int? Prev,
    int? Next,
    int Last,
    int Pages,
    int Items,
    IReadOnlyList<T> Data);

public enum ConsumptionRange
{
    Day,
    Week,
    Month,
    Year
}
