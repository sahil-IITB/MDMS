using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using MDMS.Application.Features.Enterprise;
using MDMS.Application.Features.Users;
using MDMS.Application.Features.Zones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers.Enterprise;

[ApiController]
[Authorize(Roles = "Enterprise Admin")]
[Route("api/users")]
public sealed class EnterpriseUsersController(
    IUserQueryService userQueryService,
    IEnterpriseStatusCommandService statusCommandService,
    IUserCommandService userCommandService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResultDto<EnterpriseUserDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResultDto<EnterpriseUserDto>>> GetUsers(
        [FromQuery] EnterpriseListRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryParseCategory(request.Category, out var category))
        {
            return InvalidQuery("Category is not supported.");
        }

        bool? isActive = request.Status switch
        {
            null or "" => null,
            _ when string.Equals(request.Status, "all", StringComparison.OrdinalIgnoreCase) => null,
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
                request.ZoneId,
                request.Page,
                request.PageSize,
                request.Search,
                isActive,
                category,
                sortBy,
                IsDescending(request.SortOrder)),
            cancellationToken);

        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateUserDetails(
        Guid id, UserDetailsRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
        {
            return Unauthorized();
        }

        return await userCommandService.UpdateDetailsAsync(id, request.Name, request.Phone, actorId, cancellationToken)
            ? NoContent() : NotFound();
    }

    public sealed record UserDetailsRequest(
        [Required, StringLength(140)] string Name,
        [Phone, StringLength(40)] string? Phone);

    [HttpPatch("{id:guid}/status")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserStatus(
        Guid id,
        [FromBody] EnterpriseStatusUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var isActive = request.Status.ToUpperInvariant() switch
        {
            "ACTIVE" => true,
            "DEACTIVATED" => false,
            _ => (bool?)null
        };
        if (!isActive.HasValue)
        {
            return InvalidStatus("Only Active and Deactivated user statuses are supported.");
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
        {
            return Unauthorized();
        }

        var updated = await statusCommandService.UpdateUserStatusAsync(
            id,
            isActive.Value,
            actorId,
            cancellationToken);
        return updated
            ? NoContent()
            : NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "User not found"
            });
    }

    [HttpPatch("{id:guid}/role")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateUserRole(
        Guid id,
        [FromBody] EnterpriseUserRoleUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var role = request.Role?.Trim().ToUpperInvariant() switch
        {
            "ZONE ADMIN" => AssignableUserRole.ZoneAdmin,
            "CONSUMER" => AssignableUserRole.Consumer,
            _ => (AssignableUserRole?)null
        };
        if (!role.HasValue)
        {
            ModelState.AddModelError("role", "Only Consumer and Zone Admin roles can be assigned.");
            return BadRequest(new ValidationProblemDetails(ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid user role"
            });
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
        {
            return Unauthorized();
        }

        var error = await userCommandService.UpdateRoleAsync(
            id,
            role.Value,
            actorId,
            cancellationToken);
        return error switch
        {
            null => NoContent(),
            UserRoleChangeError.UserNotFound => NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "User not found"
            }),
            UserRoleChangeError.RoleChangeNotAllowed => RoleConflict(
                "Only users with the Consumer or Zone Admin role can be changed here."),
            UserRoleChangeError.ConsumerOwnsMeters => RoleConflict(
                "A Consumer who owns meters cannot be changed to Zone Admin."),
            UserRoleChangeError.ZoneAdminAssignedToZone => RoleConflict(
                "Unassign this Zone Admin from their zone before changing them to Consumer."),
            UserRoleChangeError.TargetRoleUnavailable => RoleConflict(
                "The requested role is not configured in this database."),
            _ => throw new ArgumentOutOfRangeException(nameof(error))
        };
    }

    private BadRequestObjectResult InvalidQuery(string message)
    {
        ModelState.AddModelError("query", message);
        return BadRequest(new ValidationProblemDetails(ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid user query"
        });
    }

    private BadRequestObjectResult InvalidStatus(string message)
    {
        ModelState.AddModelError("status", message);
        return BadRequest(new ValidationProblemDetails(ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid user status"
        });
    }

    private static ConflictObjectResult RoleConflict(string detail)
    {
        return new ConflictObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "User role cannot be changed",
            Detail = detail
        });
    }

    private static bool TryParseCategory(
        string? value,
        out EnterpriseUserCategory category)
    {
        var categoryName = Enum.GetNames<EnterpriseUserCategory>()
            .FirstOrDefault(name =>
                string.Equals(name, value ?? "All", StringComparison.OrdinalIgnoreCase));
        if (categoryName is null)
        {
            category = default;
            return false;
        }

        category = Enum.Parse<EnterpriseUserCategory>(categoryName);
        return true;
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
