using System.Security.Claims;
using MDMS.Application.Features.Alerts;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers.Enterprise;

[ApiController]
[Route("api/alerts")]
public sealed class EnterpriseAlertsController(
    IAlertQueryService alertQueryService,
    IAlertCommandService alertCommandService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResultDto<AlertDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResultDto<AlertDto>>> GetAlerts(
        [FromQuery] EnterpriseListRequest request,
        CancellationToken cancellationToken)
    {
        AlertSeverity? severity = null;
        if (!string.IsNullOrWhiteSpace(request.Severity) &&
            !string.Equals(request.Severity, "all", StringComparison.OrdinalIgnoreCase))
        {
            if (!TryParseEnum(request.Severity, out AlertSeverity parsedSeverity))
            {
                return InvalidQuery("Severity is not supported.");
            }

            severity = parsedSeverity;
        }

        AlertStatus? status = null;
        var excludeResolved = false;
        if (!string.IsNullOrWhiteSpace(request.Status) &&
            !string.Equals(request.Status, "all", StringComparison.OrdinalIgnoreCase))
        {
            if (string.Equals(request.Status, "unresolved", StringComparison.OrdinalIgnoreCase))
            {
                excludeResolved = true;
            }
            else if (!TryParseEnum(request.Status, out AlertStatus parsedStatus))
            {
                return InvalidQuery("Status is not supported.");
            }
            else
            {
                status = parsedStatus;
            }
        }

        if (!TryParseEnum(request.SortBy, out AlertSortField sortBy))
        {
            return InvalidQuery("SortBy is not supported.");
        }

        var result = await alertQueryService.GetAlertsAsync(
            new AlertListQuery(
                request.ZoneId,
                request.Page,
                request.PageSize,
                request.Search,
                severity,
                status,
                excludeResolved,
                sortBy,
                IsDescending(request.SortOrder)),
            cancellationToken);

        return Ok(result);
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Enterprise Admin")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAlertStatus(
        Guid id,
        [FromBody] AlertStatusUpdateRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<AlertStatus>(request.Status, ignoreCase: true, out var status) ||
            status is not (AlertStatus.Acknowledged or AlertStatus.Resolved))
        {
            return InvalidStatus(
                "Only Acknowledged and Resolved alert statuses are supported.");
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
        {
            return Unauthorized();
        }

        var result = await alertCommandService.UpdateStatusAsync(
            id,
            status,
            actorId,
            cancellationToken);
        return result.Error switch
        {
            null => NoContent(),
            AlertCommandError.AlertNotFound => NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Alert not found"
            }),
            AlertCommandError.InvalidStatusTransition => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Alert status cannot be changed",
                Detail = "Only open alerts can be acknowledged or resolved, and only acknowledged alerts can be resolved."
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(result.Error))
        };
    }

    private BadRequestObjectResult InvalidQuery(string message)
    {
        ModelState.AddModelError("query", message);
        return BadRequest(new ValidationProblemDetails(ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid alert query"
        });
    }

    private BadRequestObjectResult InvalidStatus(string message)
    {
        ModelState.AddModelError("status", message);
        return BadRequest(new ValidationProblemDetails(ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid alert status"
        });
    }

    private static bool IsDescending(string sortOrder)
    {
        return string.Equals(sortOrder, "desc", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryParseEnum<TEnum>(string? value, out TEnum result)
        where TEnum : struct, Enum
    {
        var enumName = Enum.GetNames<TEnum>()
            .FirstOrDefault(name =>
                string.Equals(name, value, StringComparison.OrdinalIgnoreCase));
        if (enumName is null)
        {
            result = default;
            return false;
        }

        result = Enum.Parse<TEnum>(enumName);
        return true;
    }
}
