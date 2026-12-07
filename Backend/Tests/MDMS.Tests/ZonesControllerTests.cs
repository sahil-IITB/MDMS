using MDMS.API.Controllers.Zones;
using MDMS.Application.Features.Zones;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Tests;

public sealed class ZonesControllerTests
{
    [Fact]
    public async Task GetZones_ReturnsPagedResponse()
    {
        var expected = new PagedResultDto<ZoneDto>([], 0);
        var service = new StubZoneQueryService(expected, null);
        var controller = new ZonesController(service, new StubZoneCommandService());

        var result = await controller.GetZones(new ZoneListRequest(), CancellationToken.None);

        var response = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, response.Value);
        Assert.Equal(ZoneSortField.ZoneCode, service.LastQuery?.SortBy);
    }

    [Fact]
    public async Task GetZones_RejectsUnsupportedSortField()
    {
        var service = new StubZoneQueryService(new PagedResultDto<ZoneDto>([], 0), null);
        var controller = new ZonesController(service, new StubZoneCommandService());

        var result = await controller.GetZones(
            new ZoneListRequest { SortBy = "passwordHash" },
            CancellationToken.None);

        var response = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, response.StatusCode);
        Assert.Null(service.LastQuery);
    }

    [Fact]
    public async Task GetZoneById_ReturnsNotFoundWhenMissing()
    {
        var controller = new ZonesController(
            new StubZoneQueryService(new PagedResultDto<ZoneDto>([], 0), null),
            new StubZoneCommandService());

        var result = await controller.GetZoneById(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    private sealed class StubZoneQueryService(
        PagedResultDto<ZoneDto> page,
        ZoneDto? zone) : IZoneQueryService
    {
        public ZoneListQuery? LastQuery { get; private set; }

        public Task<bool> ZoneExistsAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(zone?.Id == id);
        }

        public Task<PagedResultDto<ZoneDto>> GetZonesAsync(
            ZoneListQuery query,
            CancellationToken cancellationToken = default)
        {
            LastQuery = query;
            return Task.FromResult(page);
        }

        public Task<ZoneDto?> GetZoneByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(zone);
        }

        public Task<ZoneSummaryDto?> GetZoneSummaryAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<ZoneSummaryDto?>(null);
        }
    }

    private sealed class StubZoneCommandService : IZoneCommandService
    {
        public Task<ZoneCommandResult> CreateAsync(
            ZoneMutationDto mutation,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ZoneCommandResult(
                null,
                ZoneCommandError.ZoneNotFound));
        }

        public Task<ZoneCommandResult> UpdateAsync(
            Guid zoneId,
            ZoneMutationDto mutation,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ZoneCommandResult(
                null,
                ZoneCommandError.ZoneNotFound));
        }

        public Task<ZoneCommandResult> UpdateStatusAsync(
            Guid zoneId,
            MDMS.Domain.Enums.ZoneStatus status,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ZoneCommandResult(
                null,
                ZoneCommandError.ZoneNotFound));
        }
    }
}
