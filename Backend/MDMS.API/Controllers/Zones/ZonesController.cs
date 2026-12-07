using MDMS.Application.Features.Zones;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MDMS.API.Controllers.Zones;

[ApiController]
[Authorize(Roles = "Enterprise Admin")]
[Route("api/zones")]
public sealed class ZonesController(
    IZoneQueryService zoneQueryService,
    IZoneCommandService zoneCommandService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResultDto<ZoneDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResultDto<ZoneDto>>> GetZones(
        [FromQuery] ZoneListRequest request,
        CancellationToken cancellationToken)
    {
        ZoneStatus? status = null;
        if (request.Status is not null &&
            Enum.TryParse<ZoneStatus>(request.Status, ignoreCase: true, out var parsedStatus))
        {
            status = parsedStatus;
        }

        if (!Enum.TryParse<ZoneSortField>(request.SortBy, ignoreCase: true, out var sortBy) ||
            !Enum.IsDefined(sortBy))
        {
            ModelState.AddModelError(nameof(request.SortBy), "Unsupported zone sort field.");
            return BadRequest(new ValidationProblemDetails(ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid zone query"
            });
        }

        var query = new ZoneListQuery(
            request.Page,
            request.PageSize,
            request.Search,
            status,
            sortBy,
            string.Equals(request.SortOrder, "desc", StringComparison.OrdinalIgnoreCase));

        var result = await zoneQueryService.GetZonesAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ZoneDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ZoneDto>> GetZoneById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var zone = await zoneQueryService.GetZoneByIdAsync(id, cancellationToken);
        if (zone is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Zone not found"
            });
        }

        return Ok(zone);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ProducesResponseType<ZoneDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateZone(
        [FromBody] ZoneMutationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await zoneCommandService.CreateAsync(request.ToDto(), actorId, cancellationToken);
            return ToMutationResult(result, created: true);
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

    [HttpPut("{id:guid}")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType<ZoneDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateZone(
        Guid id,
        [FromBody] ZoneMutationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        if (!request.AdminId.HasValue)
        {
            return InvalidMutation("adminId", "Select an existing Zone Admin when editing a zone.");
        }

        var result = await zoneCommandService.UpdateAsync(
            id,
            request.ToDto(),
            actorId,
            cancellationToken);
        return ToMutationResult(result, created: false);
    }

    [HttpPatch("{id:guid}/status")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType<ZoneDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateZoneStatus(
        Guid id,
        [FromBody] ZoneStatusUpdateRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<ZoneStatus>(request.Status, ignoreCase: true, out var status) ||
            !Enum.IsDefined(status))
        {
            return InvalidMutation("status", "Unsupported zone status.");
        }

        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized();
        }

        var result = await zoneCommandService.UpdateStatusAsync(
            id,
            status,
            actorId,
            cancellationToken);
        return ToMutationResult(result, created: false);
    }

    private IActionResult ToMutationResult(ZoneCommandResult result, bool created)
    {
        if (result.Error.HasValue)
        {
            return result.Error.Value switch
            {
                ZoneCommandError.ZoneNotFound => NotFound(new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Zone not found"
                }),
                ZoneCommandError.AdminEmailInUse => Conflict(new ProblemDetails
                {
                    Title = "An account already exists for this email."
                }),
                ZoneCommandError.AdminCreationFailed =>
                    InvalidMutation("adminEmail", "Could not create the Zone Admin account."),
                ZoneCommandError.AdminAlreadyAssigned => Conflict(new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Zone admin is already assigned",
                    Detail = "Choose an unassigned Zone Admin."
                }),
                ZoneCommandError.AdminNotFound =>
                    InvalidMutation("adminId", "The selected admin was not found."),
                ZoneCommandError.AdminInactive =>
                    InvalidMutation("adminId", "The selected admin is inactive."),
                ZoneCommandError.AdminMustHaveZoneAdminRole =>
                    InvalidMutation("adminId", "The selected user must have the Zone Admin role."),
                _ => throw new ArgumentOutOfRangeException(nameof(result.Error))
            };
        }

        var zone = result.Zone
            ?? throw new InvalidOperationException("A successful zone command must return a zone.");
        return created
            ? CreatedAtAction(nameof(GetZoneById), new { id = zone.Id }, zone)
            : Ok(zone);
    }

    private BadRequestObjectResult InvalidMutation(string field, string message)
    {
        ModelState.AddModelError(field, message);
        return BadRequest(new ValidationProblemDetails(ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid zone change"
        });
    }

    private bool TryGetActorId(out Guid actorId)
    {
        return Guid.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out actorId);
    }
}
