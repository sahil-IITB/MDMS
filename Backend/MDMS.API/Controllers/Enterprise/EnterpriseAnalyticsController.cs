using MDMS.Application.Features.Analytics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers.Enterprise;

[ApiController]
[Authorize(Roles = "Enterprise Admin")]
[Route("api/analytics")]
public sealed class EnterpriseAnalyticsController(
    IEnterpriseAnalyticsQueryService analyticsQueryService) : ControllerBase
{
    [HttpGet("zone-map")]
    public async Task<ActionResult<IReadOnlyList<ZoneMapPointDto>>> GetZoneMap(CancellationToken cancellationToken) =>
        Ok(await analyticsQueryService.GetZoneMapAsync(cancellationToken));

    [HttpGet("dashboard")]
    [ProducesResponseType<EnterpriseDashboardDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<EnterpriseDashboardDto>> GetDashboard(
        CancellationToken cancellationToken)
    {
        return Ok(await analyticsQueryService.GetDashboardAsync(cancellationToken));
    }

    [HttpGet("zone-averages")]
    [ProducesResponseType<IReadOnlyList<ZoneConsumptionAverageDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ZoneConsumptionAverageDto>>> GetZoneAverages(
        CancellationToken cancellationToken)
    {
        return Ok(await analyticsQueryService.GetZoneAveragesAsync(cancellationToken));
    }

    [HttpGet("zone-comparison")]
    [ProducesResponseType<IReadOnlyList<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<object>>> GetZoneComparison(
        [FromQuery] string period = "Month",
        CancellationToken cancellationToken = default)
    {
        var periodName = Enum.GetNames<EnterpriseReportPeriod>()
            .FirstOrDefault(name =>
                string.Equals(name, period, StringComparison.OrdinalIgnoreCase));
        if (periodName is null)
        {
            ModelState.AddModelError(nameof(period), "Unsupported report period.");
            return BadRequest(new ValidationProblemDetails(ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid analytics query"
            });
        }

        var reportPeriod = Enum.Parse<EnterpriseReportPeriod>(periodName);
        var rows = await analyticsQueryService.GetZoneComparisonAsync(
            reportPeriod,
            cancellationToken);
        var response = rows.Select(row =>
        {
            var values = new Dictionary<string, object>
            {
                ["id"] = row.Id,
                ["period"] = row.Period,
                ["label"] = row.Label
            };
            foreach (var zoneTotal in row.ZoneTotals)
            {
                values[zoneTotal.Key] = zoneTotal.Value;
            }

            return (object)values;
        }).ToArray();

        return Ok(response);
    }

    [HttpGet("user-status-by-year")]
    [ProducesResponseType<IReadOnlyList<UserStatusYearDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserStatusYearDto>>> GetUserStatusByYear(
        CancellationToken cancellationToken)
    {
        return Ok(await analyticsQueryService.GetUserStatusByYearAsync(cancellationToken));
    }
}
