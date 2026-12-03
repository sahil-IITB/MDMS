using System.Security.Claims;
using MDMS.Application.Features.Enterprise;
using MDMS.Application.Features.Meters;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers.Enterprise;

[ApiController]
[Route("api/meters")]
public sealed class EnterpriseMetersController(
    IMeterQueryService meterQueryService,
    IEnterpriseStatusCommandService statusCommandService,
    IMeterCommandService meterCommandService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResultDto<MeterDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResultDto<MeterDto>>> GetMeters(
        [FromQuery] EnterpriseListRequest request,
        CancellationToken cancellationToken)
    {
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
                request.ZoneId,
                request.Page,
                request.PageSize,
                request.Search,
                status,
                sortBy,
                IsDescending(request.SortOrder)),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Enterprise Admin")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType<MeterDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateMeter(
        [FromBody] MeterMutationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        var result = await meterCommandService.CreateAsync(
            request.ToDto(),
            actorId,
            cancellationToken);
        return ToMutationResult(result, created: true);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Enterprise Admin")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType<MeterDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMeter(
        Guid id,
        [FromBody] MeterUpdateRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        var result = await meterCommandService.UpdateAsync(
            id,
            request.ToDto(),
            actorId,
            cancellationToken);
        return ToMutationResult(result, created: false);
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Enterprise Admin")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMeterStatus(
        Guid id,
        [FromBody] EnterpriseStatusUpdateRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<MeterStatus>(request.Status, ignoreCase: true, out var status) ||
            status is not (MeterStatus.Active or MeterStatus.Deactivated))
        {
            return InvalidStatus("Only Active and Deactivated meter statuses are supported.");
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
        {
            return Unauthorized();
        }

        var updated = await statusCommandService.UpdateMeterStatusAsync(
            id,
            status,
            actorId,
            cancellationToken);
        return updated
            ? NoContent()
            : NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Meter not found"
            });
    }

    private BadRequestObjectResult InvalidQuery(string message)
    {
        ModelState.AddModelError("query", message);
        return BadRequest(new ValidationProblemDetails(ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid meter query"
        });
    }

    private BadRequestObjectResult InvalidStatus(string message)
    {
        ModelState.AddModelError("status", message);
        return BadRequest(new ValidationProblemDetails(ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid meter status"
        });
    }

    private IActionResult ToMutationResult(MeterCommandResult result, bool created)
    {
        if (result.Error.HasValue)
        {
            return result.Error.Value switch
            {
                MeterCommandError.MeterNotFound => NotFound(new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Meter not found"
                }),
                MeterCommandError.MeterNumberAlreadyExists => Conflict(new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Meter ID already exists",
                    Detail = "Enter a unique meter ID."
                }),
                MeterCommandError.ZoneNotFound =>
                    InvalidMutation("zoneId", "The selected zone was not found."),
                MeterCommandError.ZoneInactive =>
                    InvalidMutation("zoneId", "Meters can only be added to active zones."),
                MeterCommandError.ConsumerNotFound =>
                    InvalidMutation("ownerId", "The selected consumer was not found."),
                MeterCommandError.ConsumerInactive =>
                    InvalidMutation("ownerId", "The selected consumer is inactive."),
                MeterCommandError.ConsumerMustBelongToSelectedZone =>
                    InvalidMutation("ownerId", "Select an active consumer assigned to the selected zone."),
                _ => throw new ArgumentOutOfRangeException(nameof(result.Error))
            };
        }

        var meter = result.Meter
            ?? throw new InvalidOperationException("A successful meter command must return a meter.");
        return created
            ? StatusCode(StatusCodes.Status201Created, meter)
            : Ok(meter);
    }

    private BadRequestObjectResult InvalidMutation(string field, string message)
    {
        ModelState.AddModelError(field, message);
        return BadRequest(new ValidationProblemDetails(ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid meter change"
        });
    }

    private bool TryGetActorId(out Guid actorId)
    {
        return Guid.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out actorId);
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
