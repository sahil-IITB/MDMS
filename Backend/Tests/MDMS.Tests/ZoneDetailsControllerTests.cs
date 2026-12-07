using MDMS.API.Controllers.Zones;
using MDMS.Application.Features.Meters;
using MDMS.Application.Features.Users;
using MDMS.Application.Features.Zones;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Tests;

public sealed class ZoneDetailsControllerTests
{
    [Fact]
    public async Task GetMeters_MapsAllStatusToNoStatusFilter()
    {
        var zoneId = Guid.NewGuid();
        var meters = new StubMeterQueryService();
        var controller = new ZoneDetailsController(
            new StubZoneQueryService(zoneId),
            meters,
            new StubUserQueryService());

        var result = await controller.GetMeters(
            zoneId,
            new ZoneChildListRequest { Status = "all", SortBy = "meterNo" },
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.NotNull(meters.LastQuery);
        Assert.Null(meters.LastQuery.Status);
        Assert.Equal(MeterSortField.MeterNo, meters.LastQuery.SortBy);
    }

    [Fact]
    public async Task GetUsers_ReturnsNotFoundForMissingZone()
    {
        var users = new StubUserQueryService();
        var controller = new ZoneDetailsController(
            new StubZoneQueryService(Guid.NewGuid()),
            new StubMeterQueryService(),
            users);

        var result = await controller.GetUsers(
            Guid.NewGuid(),
            new ZoneChildListRequest { SortBy = "userCode" },
            CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Null(users.LastQuery);
    }

    private sealed class StubZoneQueryService(Guid existingZoneId) : IZoneQueryService
    {
        public Task<bool> ZoneExistsAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(id == existingZoneId);
        }

        public Task<PagedResultDto<ZoneDto>> GetZonesAsync(
            ZoneListQuery query,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new PagedResultDto<ZoneDto>([], 0));
        }

        public Task<ZoneDto?> GetZoneByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<ZoneDto?>(null);
        }

        public Task<ZoneSummaryDto?> GetZoneSummaryAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<ZoneSummaryDto?>(null);
        }
    }

    private sealed class StubMeterQueryService : IMeterQueryService
    {
        public MeterListQuery? LastQuery { get; private set; }

        public Task<PagedResultDto<MeterDto>> GetMetersAsync(
            MeterListQuery query,
            CancellationToken cancellationToken = default)
        {
            LastQuery = query;
            return Task.FromResult(new PagedResultDto<MeterDto>([], 0));
        }
    }

    private sealed class StubUserQueryService : IUserQueryService
    {
        public EnterpriseUserListQuery? LastQuery { get; private set; }

        public Task<PagedResultDto<EnterpriseUserDto>> GetUsersAsync(
            EnterpriseUserListQuery query,
            CancellationToken cancellationToken = default)
        {
            LastQuery = query;
            return Task.FromResult(new PagedResultDto<EnterpriseUserDto>([], 0));
        }
    }
}
