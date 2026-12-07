using MDMS.Application.Features.Meters;
using MDMS.Application.Features.Users;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers.Zones;

[ApiController]
[Authorize(Roles = "Enterprise Admin")]
[Route("api/zones/{zoneId:guid}")]
public sealed class ZoneDetailsController(
    IZoneQueryService zoneQueryService,
    IMeterQueryService meterQueryService,
    IUserQueryService userQueryService) : ControllerBase
{
    [HttpGet("summary")]
    [ProducesResponseType<ZoneSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ZoneSummaryDto>> GetSummary(
        Guid zoneId,
        CancellationToken cancellationToken)
    {
        var summary = await zoneQueryService.GetZoneSummaryAsync(zoneId, cancellationToken);
        if (summary is null)
        {
            return ZoneNotFound(zoneId);
        }

        return Ok(summary);
    }

    [HttpGet("meters")]
    [ProducesResponseType<PagedResultDto<MeterDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResultDto<MeterDto>>> GetMeters(
        Guid zoneId,
        [FromQuery] ZoneChildListRequest request,
        CancellationToken cancellationToken)
    {
        if (!await zoneQueryService.ZoneExistsAsync(zoneId, cancellationToken))
        {
            return ZoneNotFound(zoneId);
        }

        MeterStatus? status = null;
        if (!string.IsNullOrWhiteSpace(request.Status) &&
            !string.Equals(request.Status, "all", StringComparison.OrdinalIgnoreCase))
        {
            if (!TryParseEnum(request.Status, out MeterStatus parsedStatus))
            {
                return InvalidQuery("Status is not supported.");
            }

            status = parsedStatus;
        }

        if (!TryParseEnum(request.SortBy, out MeterSortField sortBy))
        {
            return InvalidQuery("SortBy is not supported.");
        }

        var result = await meterQueryService.GetMetersAsync(
            new MeterListQuery(
                zoneId,
                request.Page,
                request.PageSize,
                request.Search,
                status,
                sortBy,
                IsDescending(request.SortOrder)),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("users")]
    [ProducesResponseType<PagedResultDto<EnterpriseUserDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResultDto<EnterpriseUserDto>>> GetUsers(
        Guid zoneId,
        [FromQuery] ZoneChildListRequest request,
        CancellationToken cancellationToken)
    {
        if (!await zoneQueryService.ZoneExistsAsync(zoneId, cancellationToken))
        {
            return ZoneNotFound(zoneId);
        }

        bool? isActive = request.Status switch
        {
            null or "" or "all" => null,
            _ when string.Equals(request.Status, "Active", StringComparison.OrdinalIgnoreCase) => true,
            _ when string.Equals(request.Status, "Deactivated", StringComparison.OrdinalIgnoreCase) => false,
            _ => null
        };
        if (request.Status is not null &&
            !string.Equals(request.Status, "all", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(request.Status, "Active", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(request.Status, "Deactivated", StringComparison.OrdinalIgnoreCase))
        {
            return InvalidQuery("Status is not supported.");
        }

        if (!TryParseEnum(request.SortBy, out EnterpriseUserSortField sortBy))
        {
            return InvalidQuery("SortBy is not supported.");
        }

        var result = await userQueryService.GetUsersAsync(
            new EnterpriseUserListQuery(
                zoneId,
                request.Page,
                request.PageSize,
                request.Search,
                isActive,
                EnterpriseUserCategory.All,
                sortBy,
                IsDescending(request.SortOrder)),
            cancellationToken);

        return Ok(result);
    }

    private NotFoundObjectResult ZoneNotFound(Guid zoneId)
    {
        return NotFound(new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "Zone not found",
            Detail = $"No zone exists with ID {zoneId}."
        });
    }

    private BadRequestObjectResult InvalidQuery(string message)
    {
        ModelState.AddModelError("query", message);
        return BadRequest(new ValidationProblemDetails(ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid zone query"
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
