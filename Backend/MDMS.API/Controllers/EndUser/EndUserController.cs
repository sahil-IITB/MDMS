using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using MDMS.Application.Features.Billing;
using MDMS.Application.Features.EndUser;
using MDMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers.EndUser;

[ApiController]
[Authorize(Roles = "End-user")]
[Route("api/end-user")]
public sealed class EndUserController(
    IEndUserService endUserService,
    IBillPaymentService billPaymentService) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardSummaryDto>> GetDashboard(CancellationToken cancellationToken)
    {
        var applicationUserId = GetApplicationUserId();
        if (!applicationUserId.HasValue)
        {
            return Unauthorized();
        }

        var dashboard = await endUserService.GetDashboardAsync(applicationUserId.Value, cancellationToken);
        return dashboard is null ? NotFound(AccountNotConfigured()) : Ok(dashboard);
    }

    [HttpGet("consumption")]
    public async Task<ActionResult<IReadOnlyList<ConsumptionPointDto>>> GetConsumption(
        [FromQuery] string range = "Day",
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<ConsumptionRange>(range, ignoreCase: true, out var consumptionRange) ||
            !Enum.IsDefined(consumptionRange))
        {
            ModelState.AddModelError(nameof(range), "Range must be Day, Week, Month, or Year.");
            return ValidationProblem(ModelState);
        }

        var applicationUserId = GetApplicationUserId();
        if (!applicationUserId.HasValue)
        {
            return Unauthorized();
        }

        var consumption = await endUserService.GetConsumptionAsync(
            applicationUserId.Value,
            consumptionRange,
            cancellationToken);
        return consumption is null ? NotFound(AccountNotConfigured()) : Ok(consumption);
    }

    [HttpGet("meter-readings")]
    public async Task<ActionResult<PagedResult<MeterReadingDto>>> GetMeterReadings(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery, Range(1, 1_000_000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 10,
        [FromQuery, StringLength(25)] string? sort = null,
        [FromQuery] bool descending = true,
        CancellationToken cancellationToken = default)
    {
        if (endDate == DateOnly.MaxValue || (startDate.HasValue && endDate.HasValue && startDate > endDate))
        {
            ModelState.AddModelError(nameof(startDate), "Start date must be on or before end date.");
            return ValidationProblem(ModelState);
        }

        var applicationUserId = GetApplicationUserId();
        if (!applicationUserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await endUserService.GetMeterReadingsAsync(
            applicationUserId.Value,
            startDate,
            endDate,
            page,
            pageSize,
            cancellationToken, sort, descending);
        return result is null ? NotFound(AccountNotConfigured()) : Ok(result);
    }

    [HttpGet("bills")]
    public async Task<ActionResult<PagedResult<BillDto>>> GetBills(
        [FromQuery] string? status,
        [FromQuery, StringLength(100)] string? search,
        [FromQuery, Range(1, 1_000_000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 8,
        [FromQuery, StringLength(25)] string? sort = null,
        [FromQuery] bool descending = true,
        CancellationToken cancellationToken = default)
    {
        BillStatus? billStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<BillStatus>(status, ignoreCase: true, out var parsedStatus) ||
                !Enum.IsDefined(parsedStatus))
            {
                ModelState.AddModelError(nameof(status), "Status must be Paid, Pending, or Overdue.");
                return ValidationProblem(ModelState);
            }

            billStatus = parsedStatus;
        }

        var applicationUserId = GetApplicationUserId();
        if (!applicationUserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await endUserService.GetBillsAsync(
            applicationUserId.Value,
            billStatus,
            search,
            page,
            pageSize,
            cancellationToken, sort, descending);
        return result is null ? NotFound(AccountNotConfigured()) : Ok(result);
    }

    [HttpGet("bills/{billId:guid}")]
    public async Task<ActionResult<BillDto>> GetBill(Guid billId, CancellationToken cancellationToken)
    {
        var applicationUserId = GetApplicationUserId();
        if (!applicationUserId.HasValue)
        {
            return Unauthorized();
        }

        var bill = await endUserService.GetBillAsync(applicationUserId.Value, billId, cancellationToken);
        return bill is null ? NotFound() : Ok(bill);
    }

    [HttpGet("bills/{billId:guid}/readings")]
    public async Task<ActionResult<IReadOnlyList<BillDailyReadingDto>>> GetBillReadings(
        Guid billId,
        CancellationToken cancellationToken)
    {
        var applicationUserId = GetApplicationUserId();
        if (!applicationUserId.HasValue)
        {
            return Unauthorized();
        }

        var readings = await endUserService.GetBillReadingsAsync(
            applicationUserId.Value,
            billId,
            cancellationToken);
        return readings is null ? NotFound() : Ok(readings);
    }

    [HttpGet("payments")]
    public async Task<ActionResult<PagedResult<PaymentDto>>> GetPayments(
        [FromQuery, Range(1, 1_000_000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var applicationUserId = GetApplicationUserId();
        if (!applicationUserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await endUserService.GetPaymentsAsync(
            applicationUserId.Value,
            page,
            pageSize,
            cancellationToken);
        return result is null ? NotFound(AccountNotConfigured()) : Ok(result);
    }

    [HttpPost("bills/{billId:guid}/payments")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<BillPaymentDto>> PayBill(
        Guid billId,
        [FromBody] BillPaymentRequest request,
        CancellationToken cancellationToken)
    {
        var applicationUserId = GetApplicationUserId();
        if (!applicationUserId.HasValue)
        {
            return Unauthorized();
        }

        try
        {
            var result = await billPaymentService.PayAsync(
                applicationUserId.Value,
                billId,
                request.Method,
                cancellationToken,
                request.SimulateFailure);
            return result.Error switch
            {
                BillPaymentError.None => Ok(result.Payment),
                BillPaymentError.BillNotFound => NotFound(),
                BillPaymentError.AlreadyPaid => Conflict(BillAlreadyPaid()),
                BillPaymentError.InvalidMethod => BadRequest(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Payment method not supported",
                    Detail = "Choose UPI, Card, or Net banking."
                }),
                _ => throw new ArgumentOutOfRangeException(nameof(result.Error))
            };
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is Npgsql.PostgresException
            {
                SqlState: Npgsql.PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_Payments_BillId"
            })
        {
            return Conflict(BillAlreadyPaid());
        }
    }

    [HttpGet("notifications")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<PagedResult<EndUserNotificationDto>>> GetNotifications(
        [FromQuery] bool unreadOnly = false,
        [FromQuery, Range(1, 1_000_000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 8,
        [FromQuery, StringLength(120)] string? search = null,
        [FromQuery] bool descending = true,
        CancellationToken cancellationToken = default)
    {
        var applicationUserId = GetApplicationUserId();
        if (!applicationUserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await endUserService.GetNotificationsAsync(
            applicationUserId.Value,
            unreadOnly,
            page,
            pageSize,
            cancellationToken, search, descending);
        return result is null ? NotFound(AccountNotConfigured()) : Ok(result);
    }

    [HttpPut("notifications/{notificationId:guid}/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNotificationRead(
        Guid notificationId,
        CancellationToken cancellationToken)
    {
        var applicationUserId = GetApplicationUserId();
        if (!applicationUserId.HasValue)
        {
            return Unauthorized();
        }

        var result = await endUserService.MarkNotificationReadAsync(
            applicationUserId.Value,
            notificationId,
            cancellationToken);
        return result is null
            ? NotFound(AccountNotConfigured())
            : result.Value ? NoContent() : NotFound();
    }

    [HttpPost("notifications/read-all")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<object>> MarkAllNotificationsRead(CancellationToken cancellationToken)
    {
        var applicationUserId = GetApplicationUserId();
        if (!applicationUserId.HasValue)
        {
            return Unauthorized();
        }

        var updatedCount = await endUserService.MarkAllNotificationsReadAsync(
            applicationUserId.Value,
            cancellationToken);
        return updatedCount is null
            ? NotFound(AccountNotConfigured())
            : Ok(new { updatedCount });
    }

    private Guid? GetApplicationUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : null;

    private static ProblemDetails AccountNotConfigured() => new()
    {
        Status = StatusCodes.Status404NotFound,
        Title = "End-user account not configured",
        Detail = "No active customer account is linked to this signed-in user."
    };

    private static ProblemDetails BillAlreadyPaid() => new()
    {
        Status = StatusCodes.Status409Conflict,
        Title = "Bill already paid",
        Detail = "This bill already has a successful payment."
    };
}
