using MDMS.Application.Features.AuditLogs;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers.Enterprise;

[ApiController]
[Authorize(Roles = "Enterprise Admin")]
[Route("api/audit-logs")]
public sealed class EnterpriseAuditLogsController(
    IAuditLogQueryService auditLogQueryService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResultDto<AuditLogDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResultDto<AuditLogDto>>> GetAuditLogs(
        [FromQuery] AuditLogListRequest request,
        CancellationToken cancellationToken)
    {
        AuditLogStatus? status = null;
        if (!string.IsNullOrWhiteSpace(request.Status) &&
            !string.Equals(request.Status, "all", StringComparison.OrdinalIgnoreCase))
        {
            if (!TryParseEnum(request.Status, out AuditLogStatus parsedStatus))
            {
                return InvalidQuery("Status is not supported.");
            }

            status = parsedStatus;
        }

        if (request.From.HasValue &&
            request.To.HasValue &&
            request.From.Value > request.To.Value)
        {
            return InvalidQuery("The from date must not be after the to date.");
        }

        if (!TryParseEnum(request.SortBy, out AuditLogSortField sortBy))
        {
            return InvalidQuery("SortBy is not supported.");
        }

        var result = await auditLogQueryService.GetAuditLogsAsync(
            new AuditLogListQuery(
                request.Page,
                request.PageSize,
                request.Search,
                request.User,
                status,
                request.From,
                request.To,
                sortBy,
                string.Equals(request.SortOrder, "desc", StringComparison.OrdinalIgnoreCase)),
            cancellationToken);

        return Ok(result);
    }

    private BadRequestObjectResult InvalidQuery(string message)
    {
        ModelState.AddModelError("query", message);
        return BadRequest(new ValidationProblemDetails(ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid audit-log query"
        });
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
