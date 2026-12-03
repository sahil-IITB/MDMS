using MDMS.API.Controllers.Enterprise;
using MDMS.Application.Features.Analytics;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Tests;

public sealed class EnterpriseAnalyticsControllerTests
{
    [Fact]
    public async Task GetZoneComparison_FlattensZoneTotalsForChartSeries()
    {
        var controller = new EnterpriseAnalyticsController(new StubAnalyticsQueryService());

        var result = await controller.GetZoneComparison("Week", CancellationToken.None);

        var response = Assert.IsType<OkObjectResult>(result.Result);
        var rows = Assert.IsType<object[]>(response.Value);
        var row = Assert.IsType<Dictionary<string, object>>(rows[0]);
        Assert.Equal("Mon", row["label"]);
        Assert.Equal(12m, row["North Zone"]);
    }

    [Fact]
    public async Task GetZoneComparison_RejectsUnsupportedPeriod()
    {
        var controller = new EnterpriseAnalyticsController(new StubAnalyticsQueryService());

        var result = await controller.GetZoneComparison("Quarter", CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    private sealed class StubAnalyticsQueryService : IEnterpriseAnalyticsQueryService
    {
        public Task<EnterpriseDashboardDto> GetDashboardAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                new EnterpriseDashboardDto(0, 0, 0, Array.Empty<DashboardCriticalAlertDto>()));
        }

        public Task<IReadOnlyList<ZoneConsumptionAverageDto>> GetZoneAveragesAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<ZoneConsumptionAverageDto>>([]);
        }

        public Task<IReadOnlyList<ZoneConsumptionComparisonDto>> GetZoneComparisonAsync(
            EnterpriseReportPeriod period,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<ZoneConsumptionComparisonDto>>(
            [
                new ZoneConsumptionComparisonDto(
                    1,
                    period.ToString(),
                    "Mon",
                    new Dictionary<string, decimal> { ["North Zone"] = 12m })
            ]);
        }

        public Task<IReadOnlyList<UserStatusYearDto>> GetUserStatusByYearAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<UserStatusYearDto>>([]);
        }
    }
}
