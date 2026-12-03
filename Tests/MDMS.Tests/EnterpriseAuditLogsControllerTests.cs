using MDMS.API.Controllers.Enterprise;
using MDMS.Application.Features.AuditLogs;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Tests;

public sealed class EnterpriseAuditLogsControllerTests
{
    [Fact]
    public async Task GetAuditLogs_MapsFiltersAndDateRange()
    {
        var service = new StubAuditLogQueryService();
        var controller = new EnterpriseAuditLogsController(service);
        var from = new DateTimeOffset(2025, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var to = from.AddDays(1);

        var result = await controller.GetAuditLogs(
            new AuditLogListRequest
            {
                User = "Zone Admin",
                Status = "success",
                From = from,
                To = to,
                SortBy = "Timestamp"
            },
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.NotNull(service.LastQuery);
        Assert.Equal(AuditLogStatus.Success, service.LastQuery.Status);
        Assert.Equal(from, service.LastQuery.From);
        Assert.Equal(to, service.LastQuery.To);
        Assert.Equal("Zone Admin", service.LastQuery.User);
    }

    [Fact]
    public async Task GetAuditLogs_RejectsReversedDateRange()
    {
        var service = new StubAuditLogQueryService();
        var controller = new EnterpriseAuditLogsController(service);
        var from = new DateTimeOffset(2025, 12, 2, 0, 0, 0, TimeSpan.Zero);

        var result = await controller.GetAuditLogs(
            new AuditLogListRequest
            {
                From = from,
                To = from.AddDays(-1),
                SortBy = "Timestamp"
            },
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Null(service.LastQuery);
    }

    private sealed class StubAuditLogQueryService : IAuditLogQueryService
    {
        public AuditLogListQuery? LastQuery { get; private set; }

        public Task<PagedResultDto<AuditLogDto>> GetAuditLogsAsync(
            AuditLogListQuery query,
            CancellationToken cancellationToken = default)
        {
            LastQuery = query;
            return Task.FromResult(new PagedResultDto<AuditLogDto>([], 0));
        }
    }
}
