using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using MDMS.Application.Features.Zones;
using MDMS.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers.Zone;

[ApiController]
[Authorize(Roles = "Zone Admin")]
[Route("api/zone")]
public sealed class ZoneAdminController(IZoneAdminService zoneAdminService) : ControllerBase
{
    [HttpGet("profile")]
    public async Task<ActionResult<ZoneProfileDto>> GetProfile(CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var profile = await zoneAdminService.GetProfileAsync(administratorId.Value, cancellationToken);
        return profile is null ? NotFound(ZoneNotConfigured()) : Ok(profile);
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<ZoneDashboardDto>> GetDashboard(CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var dashboard = await zoneAdminService.GetDashboardAsync(administratorId.Value, cancellationToken);
        return dashboard is null ? NotFound(ZoneNotConfigured()) : Ok(dashboard);
    }

    [HttpGet("settings/defaults")]
    public async Task<ActionResult<ZoneSettingsDefaultsDto>> GetSettingsDefaults(
        CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var defaults = await zoneAdminService.GetSettingsDefaultsAsync(administratorId.Value, cancellationToken);
        return defaults is null ? NotFound(ZoneNotConfigured()) : Ok(defaults);
    }

    [HttpPut("settings")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ZoneProfileDto>> UpdateSettings(
        ZoneSettingsUpdateRequest request,
        CancellationToken cancellationToken)
    {
        if (!new[] { "5 minutes", "15 minutes", "30 minutes", "1 hour" }.Contains(request.SyncInterval) ||
            !new[] { "00:00–02:00", "02:00–04:00", "04:00–06:00", "Custom schedule" }.Contains(request.MaintenanceWindow) ||
            request.AlertThreshold is < 5 or > 100)
        {
            ModelState.AddModelError(nameof(request), "Zone settings contain unsupported values.");
            return ValidationProblem(ModelState);
        }

        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var profile = await zoneAdminService.UpdateSettingsAsync(
            administratorId.Value,
            request,
            cancellationToken);
        return profile is null ? NotFound(ZoneNotConfigured()) : Ok(profile);
    }

    [HttpGet("meters")]
    public async Task<ActionResult<IReadOnlyList<ZoneMeterDto>>> GetMeters(CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var meters = await zoneAdminService.GetMetersAsync(administratorId.Value, cancellationToken);
        return meters is null ? NotFound(ZoneNotConfigured()) : Ok(meters);
    }

    [HttpGet("meters/page")]
    public async Task<ActionResult<ZoneTablePage<ZoneMeterDto>>> GetMeterPage(
        [FromQuery] ZoneTableRequest request, CancellationToken cancellationToken)
    {
        if (GetAdministratorId() is not Guid actorId) return Unauthorized();
        var result = await zoneAdminService.GetMeterPageAsync(actorId, request.ToQuery(), cancellationToken);
        return result is null ? NotFound(ZoneNotConfigured()) : Ok(result);
    }

    [HttpGet("consumers/page")]
    public async Task<ActionResult<ZoneTablePage<ZoneConsumerDto>>> GetConsumerPage(
        [FromQuery] ZoneTableRequest request, CancellationToken cancellationToken)
    {
        if (GetAdministratorId() is not Guid actorId) return Unauthorized();
        var result = await zoneAdminService.GetConsumerPageAsync(actorId, request.ToQuery(), cancellationToken);
        return result is null ? NotFound(ZoneNotConfigured()) : Ok(result);
    }

    public sealed class ZoneTableRequest
    {
        [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
        [Range(1, 100)] public int PageSize { get; init; } = 8;
        [MaxLength(200)] public string? Search { get; init; }
        [MaxLength(30)] public string? Status { get; init; }
        [MaxLength(30)] public string? Type { get; init; }
        [MaxLength(30)] public string? Sort { get; init; }
        public bool Descending { get; init; }

        public ZoneTableQuery ToQuery() => new(Page, PageSize, Search, Status, Type, Sort, Descending);
    }

    [HttpGet("meters/{meterId:guid}")]
    public async Task<ActionResult<ZoneMeterDto>> GetMeter(Guid meterId, CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var meter = await zoneAdminService.GetMeterAsync(administratorId.Value, meterId, cancellationToken);
        return meter is null ? NotFound() : Ok(meter);
    }

    [HttpPost("meters")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ZoneMeterDto>> CreateMeter(
        ZoneMeterCreateRequest request,
        CancellationToken cancellationToken)
        => await SaveMeter(null, request, cancellationToken);

    [HttpPut("meters/{meterId:guid}")]
    [ValidateAntiForgeryToken]
    public Task<ActionResult<ZoneMeterDto>> UpdateMeter(
        Guid meterId, ZoneMeterCreateRequest request, CancellationToken cancellationToken) =>
        SaveMeter(meterId, request, cancellationToken);

    [HttpPost("meters/import-preview")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<IReadOnlyList<string>>> PreviewMeterImport(
        MeterImportPreviewRequest request, CancellationToken cancellationToken)
    {
        if (GetAdministratorId() is not Guid actorId) return Unauthorized();
        if (request.MeterNumbers.Any(number => string.IsNullOrWhiteSpace(number) || number.Length > 80))
        {
            ModelState.AddModelError(nameof(request.MeterNumbers), "Enter meter numbers up to 80 characters.");
            return ValidationProblem(ModelState);
        }

        var unavailable = await zoneAdminService.GetUnavailableMeterNumbersAsync(actorId, request.MeterNumbers, cancellationToken);
        return unavailable is null ? NotFound(ZoneNotConfigured()) : Ok(unavailable);
    }

    public sealed record MeterImportPreviewRequest([Required, MinLength(1), MaxLength(100)] string[] MeterNumbers);

    [HttpPatch("meters/status")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<IReadOnlyList<ZoneMeterDto>>> SetMeterStatus(
        ZoneMeterStatusRequest request, CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        try
        {
            var meters = await zoneAdminService.SetMeterStatusAsync(
                administratorId.Value, request.MeterIds, request.Active!.Value, cancellationToken);
            return meters is null ? NotFound() : Ok(meters);
        }
        catch (ValidationException exception)
        {
            ModelState.AddModelError(nameof(request), exception.Message);
            return ValidationProblem(ModelState);
        }
    }

    public sealed record ZoneMeterStatusRequest(
        [Required, MinLength(1), MaxLength(100)] Guid[] MeterIds,
        [Required] bool? Active);

    private async Task<ActionResult<ZoneMeterDto>> SaveMeter(
        Guid? meterId, ZoneMeterCreateRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.MeterNumber) ||
            request.MeterNumber.Length > 80 ||
            string.IsNullOrWhiteSpace(request.Customer) ||
            request.Customer.Length > 160 ||
            string.IsNullOrWhiteSpace(request.Email) ||
            !new EmailAddressAttribute().IsValid(request.Email) ||
            request.Email.Length > 256 ||
            string.IsNullOrWhiteSpace(request.Address) ||
            request.Address.Length > 300 ||
            !ZoneAdminService.IsValidMeterType(request.MeterType) ||
            string.IsNullOrWhiteSpace(request.TariffPlan) ||
            request.TariffPlan.Length > 120)
        {
            ModelState.AddModelError(nameof(request), "Provide valid meter, customer, address, type, and tariff details.");
            return ValidationProblem(ModelState);
        }

        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        try
        {
            var meter = meterId is Guid id
                ? await zoneAdminService.UpdateMeterAsync(administratorId.Value, id, request, cancellationToken)
                : await zoneAdminService.CreateMeterAsync(administratorId.Value, request, cancellationToken);
            if (meter is null)
            {
                return NotFound();
            }

            return meterId.HasValue ? Ok(meter) : CreatedAtAction(nameof(GetMeter), new { meterId = meter.Id }, meter);
        }
        catch (ValidationException exception)
        {
            ModelState.AddModelError(nameof(request), exception.Message);
            return ValidationProblem(ModelState);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException exception)
            when (exception.InnerException is Npgsql.PostgresException
            {
                SqlState: Npgsql.PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_Meters_MeterNumber"
            })
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Meter number already exists",
                Detail = "A meter with this number is already registered in the zone."
            });
        }
    }

    [HttpGet("meter-readings")]
    public async Task<ActionResult<IReadOnlyList<ZoneMeterReadingDto>>> GetMeterReadings(
        [FromQuery] Guid? meterId,
        CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var readings = await zoneAdminService.GetMeterReadingsAsync(
            administratorId.Value,
            meterId,
            cancellationToken);
        return readings is null ? NotFound(ZoneNotConfigured()) : Ok(readings);
    }

    [HttpPost("meters/{meterId:guid}/sync")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ZoneMeterOperationDto>> RequestMeterSync(
        Guid meterId,
        CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var operation = await zoneAdminService.RequestMeterSyncAsync(
            administratorId.Value,
            meterId,
            cancellationToken);
        return operation is null ? NotFound() : Ok(operation);
    }

    [HttpPost("meters/{meterId:guid}/service-requests")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ZoneMeterOperationDto>> CreateMeterServiceRequest(
        Guid meterId,
        CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var operation = await zoneAdminService.CreateMeterServiceRequestAsync(
            administratorId.Value,
            meterId,
            cancellationToken);
        return operation is null ? NotFound() : Ok(operation);
    }

    [HttpGet("reports/meter-consumption")]
    public async Task<ActionResult<IReadOnlyList<ZoneMeterConsumptionReportRow>>> GetMeterConsumptionReport(
        [FromQuery] DateOnly start, [FromQuery] DateOnly end, [FromQuery, MaxLength(100)] Guid[] meterIds,
        CancellationToken cancellationToken)
    {
        if (start == default || end < start || end == DateOnly.MaxValue || end.DayNumber - start.DayNumber > 365)
        {
            ModelState.AddModelError(nameof(end), "Choose a valid date range of up to 366 days.");
            return ValidationProblem(ModelState);
        }

        if (GetAdministratorId() is not Guid actorId) return Unauthorized();
        var result = await zoneAdminService.GetMeterConsumptionReportAsync(actorId, start, end, meterIds, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("reports/consumption")]
    public async Task<ActionResult<IReadOnlyList<ZoneConsumptionPointDto>>> GetConsumption(
        [FromQuery] string period = "Month",
        CancellationToken cancellationToken = default)
    {
        if (period is not ("Day" or "Week" or "Month" or "Year"))
        {
            ModelState.AddModelError(nameof(period), "Period must be Day, Week, Month, or Year.");
            return ValidationProblem(ModelState);
        }

        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var points = await zoneAdminService.GetConsumptionAsync(
            administratorId.Value,
            period,
            cancellationToken);
        return points is null ? NotFound(ZoneNotConfigured()) : Ok(points);
    }

    [HttpGet("reports/area-usage")]
    public async Task<ActionResult<IReadOnlyList<ZoneAreaUsageDto>>> GetAreaUsage(
        CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var usage = await zoneAdminService.GetAreaUsageAsync(administratorId.Value, cancellationToken);
        return usage is null ? NotFound(ZoneNotConfigured()) : Ok(usage);
    }

    [HttpGet("reports/library")]
    public async Task<ActionResult<IReadOnlyList<ZoneReportDto>>> GetReports(CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var reports = await zoneAdminService.GetReportsAsync(administratorId.Value, cancellationToken);
        return reports is null ? NotFound(ZoneNotConfigured()) : Ok(reports);
    }

    [HttpGet("tariff-plans")]
    public async Task<ActionResult<IReadOnlyList<ZoneTariffPlanDto>>> GetTariffPlans(
        CancellationToken cancellationToken)
    {
        var plans = await zoneAdminService.GetTariffPlansAsync(cancellationToken);
        return Ok(plans);
    }

    [HttpGet("team")]
    public async Task<ActionResult<IReadOnlyList<ZoneUserDto>>> GetTeam(CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var users = await zoneAdminService.GetUsersAsync(administratorId.Value, cancellationToken);
        return users is null ? NotFound(ZoneNotConfigured()) : Ok(users);
    }

    [HttpGet("consumers")]
    [ProducesResponseType<IReadOnlyList<ZoneConsumerDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ZoneConsumerDto>>> GetConsumers(
        CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var consumers = await zoneAdminService.GetConsumersAsync(
            administratorId.Value,
            cancellationToken);
        return consumers is null ? NotFound(ZoneNotConfigured()) : Ok(consumers);
    }

    [HttpPost("consumers")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ZoneConsumerCreateResult>> CreateConsumer(
        CreateConsumerRequest request, CancellationToken cancellationToken)
    {
        if (GetAdministratorId() is not Guid actorId)
        {
            return Unauthorized();
        }

        try
        {
            var result = await zoneAdminService.CreateConsumerAsync(actorId, request.Name, request.Email, request.Phone, cancellationToken);
            return result is null ? NotFound(ZoneNotConfigured()) : StatusCode(StatusCodes.Status201Created, result);
        }
        catch (ZoneUserAlreadyExistsException)
        {
            return Conflict(new ProblemDetails { Title = "An account already exists for this email." });
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException exception)
            when (exception.InnerException is Npgsql.PostgresException
            {
                SqlState: Npgsql.PostgresErrorCodes.UniqueViolation,
                ConstraintName: "UserNameIndex" or "EmailIndex"
            })
        {
            return Conflict(new ProblemDetails { Title = "An account already exists for this email." });
        }
    }

    [HttpPut("consumers/{consumerId:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ZoneConsumerDto>> UpdateConsumer(
        Guid consumerId, EditConsumerRequest request, CancellationToken cancellationToken)
    {
        if (GetAdministratorId() is not Guid actorId) return Unauthorized();
        var result = await zoneAdminService.UpdateConsumerAsync(actorId, consumerId, request.Name, request.Phone, null, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPatch("consumers/{consumerId:guid}/status")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ZoneConsumerDto>> SetConsumerStatus(
        Guid consumerId, ConsumerStatusRequest request, CancellationToken cancellationToken)
    {
        if (GetAdministratorId() is not Guid actorId) return Unauthorized();
        var result = await zoneAdminService.UpdateConsumerAsync(actorId, consumerId, null, null, request.Active!.Value, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    public sealed record CreateConsumerRequest(
        [Required, StringLength(140)] string Name,
        [Required, EmailAddress, StringLength(256)] string Email,
        [Required, Phone, StringLength(40)] string Phone);

    public sealed record EditConsumerRequest(
        [Required, StringLength(140)] string Name,
        [Required, Phone, StringLength(40)] string Phone);

    public sealed record ConsumerStatusRequest([Required] bool? Active);

    [HttpPost("team")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ZoneUserDto>> InviteTeamMember(
        ZoneUserInviteRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Phone) ||
            !new EmailAddressAttribute().IsValid(request.Email) ||
            !ZoneAdminService.IsValidUserRole(request.Role))
        {
            ModelState.AddModelError(nameof(request), "Provide a valid name, email, phone, and team role.");
            return ValidationProblem(ModelState);
        }

        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        try
        {
            var user = await zoneAdminService.InviteUserAsync(
                administratorId.Value,
                request,
                cancellationToken);
            return user is null
                ? NotFound(ZoneNotConfigured())
                : CreatedAtAction(nameof(GetTeam), value: user);
        }
        catch (ZoneUserAlreadyExistsException)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Team member already exists",
                Detail = "An account with this email address is already registered."
            });
        }
    }

    [HttpPatch("team/{memberId:guid}/status")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ZoneUserDto>> UpdateTeamMemberStatus(
        Guid memberId,
        ZoneUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!ZoneAdminService.IsValidUserStatus(request.Status))
        {
            ModelState.AddModelError(nameof(request.Status), "Status must be Active, Invited, or Suspended.");
            return ValidationProblem(ModelState);
        }

        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }
        try
        {
            var user = await zoneAdminService.UpdateUserStatusAsync(
                administratorId.Value,
                memberId,
                request.Status,
                cancellationToken);
            return user is null ? NotFound() : Ok(user);
        }
        catch (ZoneAdminSelfSuspensionException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Cannot suspend your own account",
                Detail = exception.Message
            });
        }
    }

    [HttpGet("alerts/page")]
    public async Task<ActionResult<ZoneTablePage<ZoneAlertDto>>> GetAlertPage(
        [FromQuery] ZoneTableRequest request, CancellationToken cancellationToken)
    {
        if (GetAdministratorId() is not Guid actorId) return Unauthorized();
        var result = await zoneAdminService.GetAlertPageAsync(actorId, request.ToQuery(), cancellationToken);
        return result is null ? NotFound(ZoneNotConfigured()) : Ok(result);
    }

    [HttpGet("alerts")]
    public async Task<ActionResult<IReadOnlyList<ZoneAlertDto>>> GetAlerts(CancellationToken cancellationToken)
    {
        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var alerts = await zoneAdminService.GetAlertsAsync(administratorId.Value, cancellationToken);
        return alerts is null ? NotFound(ZoneNotConfigured()) : Ok(alerts);
    }

    [HttpPatch("alerts/{alertId:guid}/status")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<ZoneAlertDto>> UpdateAlertStatus(
        Guid alertId,
        ZoneAlertStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!ZoneAdminService.IsValidAlertStatus(request.Status))
        {
            ModelState.AddModelError(nameof(request.Status), "Status must be Open, Acknowledged, or Resolved.");
            return ValidationProblem(ModelState);
        }

        var administratorId = GetAdministratorId();
        if (administratorId is null)
        {
            return Unauthorized();
        }

        var alert = await zoneAdminService.UpdateAlertStatusAsync(
            administratorId.Value,
            alertId,
            request.Status,
            cancellationToken);
        return alert is null ? NotFound() : Ok(alert);
    }

    private Guid? GetAdministratorId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : null;

    private static ProblemDetails ZoneNotConfigured() => new()
    {
        Status = StatusCodes.Status404NotFound,
        Title = "Zone not configured",
        Detail = "No zone is assigned to this signed-in zone administrator."
    };
}
