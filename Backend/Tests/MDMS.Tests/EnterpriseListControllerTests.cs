using System.Security.Claims;
using System.Reflection;
using MDMS.API.Controllers.Enterprise;
using MDMS.Application.Features.Enterprise;
using MDMS.Application.Features.Meters;
using MDMS.Application.Features.Users;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Tests;

public sealed class EnterpriseListControllerTests
{
    [Fact]
    public async Task GetMeters_MapsZoneAndAllStatusToQuery()
    {
        var zoneId = Guid.NewGuid();
        var service = new StubMeterQueryService();
        var controller = new EnterpriseMetersController(
            service,
            new StubEnterpriseStatusCommandService(),
            new StubMeterCommandService());

        var result = await controller.GetMeters(
            new EnterpriseListRequest
            {
                ZoneId = zoneId,
                Status = "all",
                SortBy = "MeterNo"
            },
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.NotNull(service.LastQuery);
        Assert.Equal(zoneId, service.LastQuery.ZoneId);
        Assert.Null(service.LastQuery.Status);
    }

    [Fact]
    public async Task GetUsers_MapsCategoryToQuery()
    {
        var service = new StubUserQueryService();
        var controller = new EnterpriseUsersController(
            service,
            new StubEnterpriseStatusCommandService(),
            new StubUserCommandService());

        var result = await controller.GetUsers(
            new EnterpriseListRequest
            {
                Category = "consumers",
                SortBy = "UserCode"
            },
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.NotNull(service.LastQuery);
        Assert.Equal(EnterpriseUserCategory.Consumers, service.LastQuery.Category);
    }

    [Fact]
    public async Task GetUsers_RejectsUnsupportedCategory()
    {
        var service = new StubUserQueryService();
        var controller = new EnterpriseUsersController(
            service,
            new StubEnterpriseStatusCommandService(),
            new StubUserCommandService());

        var result = await controller.GetUsers(
            new EnterpriseListRequest
            {
                Category = "superusers",
                SortBy = "UserCode"
            },
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Null(service.LastQuery);
    }

    [Fact]
    public async Task UpdateMeterStatus_MapsAllowedStatusAndRejectsPending()
    {
        var actorId = Guid.NewGuid();
        var commandService = new StubEnterpriseStatusCommandService();
        var controller = new EnterpriseMetersController(
            new StubMeterQueryService(),
            commandService,
            new StubMeterCommandService());
        SetActor(controller, actorId);

        var result = await controller.UpdateMeterStatus(
            Guid.NewGuid(),
            new EnterpriseStatusUpdateRequest { Status = "deactivated" },
            CancellationToken.None);
        var invalidResult = await controller.UpdateMeterStatus(
            Guid.NewGuid(),
            new EnterpriseStatusUpdateRequest { Status = "Pending" },
            CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(MeterStatus.Deactivated, commandService.LastMeterStatus);
        Assert.Equal(actorId, commandService.LastActorId);
        Assert.IsType<BadRequestObjectResult>(invalidResult);
        Assert.Equal(MeterStatus.Deactivated, commandService.LastMeterStatus);
    }

    [Fact]
    public async Task UpdateUserStatus_MapsStatusToActiveFlag()
    {
        var actorId = Guid.NewGuid();
        var commandService = new StubEnterpriseStatusCommandService();
        var controller = new EnterpriseUsersController(
            new StubUserQueryService(),
            commandService,
            new StubUserCommandService());
        SetActor(controller, actorId);

        var result = await controller.UpdateUserStatus(
            Guid.NewGuid(),
            new EnterpriseStatusUpdateRequest { Status = "Deactivated" },
            CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.False(commandService.LastUserIsActive);
        Assert.Equal(actorId, commandService.LastActorId);
    }

    [Fact]
    public async Task UpdateUserRole_MapsAssignableRolesAndRejectsEnterpriseAdmin()
    {
        var actorId = Guid.NewGuid();
        var commandService = new StubUserCommandService();
        var controller = new EnterpriseUsersController(
            new StubUserQueryService(),
            new StubEnterpriseStatusCommandService(),
            commandService);
        SetActor(controller, actorId);

        var result = await controller.UpdateUserRole(
            Guid.NewGuid(),
            new EnterpriseUserRoleUpdateRequest { Role = "Zone Admin" },
            CancellationToken.None);
        var invalidResult = await controller.UpdateUserRole(
            Guid.NewGuid(),
            new EnterpriseUserRoleUpdateRequest { Role = "Enterprise Admin" },
            CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(AssignableUserRole.ZoneAdmin, commandService.LastRole);
        Assert.Equal(actorId, commandService.LastActorId);
        Assert.IsType<BadRequestObjectResult>(invalidResult);
        Assert.Equal(AssignableUserRole.ZoneAdmin, commandService.LastRole);
    }

    [Fact]
    public void StatusMutationEndpoints_RequireEnterpriseAdminAndAntiforgery()
    {
        AssertStatusEndpointSecurity(
            typeof(EnterpriseMetersController),
            nameof(EnterpriseMetersController.UpdateMeterStatus));
        AssertStatusEndpointSecurity(
            typeof(EnterpriseMetersController),
            nameof(EnterpriseMetersController.CreateMeter));
        AssertStatusEndpointSecurity(
            typeof(EnterpriseMetersController),
            nameof(EnterpriseMetersController.UpdateMeter));
        AssertStatusEndpointSecurity(
            typeof(EnterpriseUsersController),
            nameof(EnterpriseUsersController.UpdateUserStatus));
        AssertStatusEndpointSecurity(
            typeof(EnterpriseUsersController),
            nameof(EnterpriseUsersController.UpdateUserRole));
    }

    private static void AssertStatusEndpointSecurity(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName);
        Assert.NotNull(method);
        var authorize = Assert.Single(method.GetCustomAttributes<AuthorizeAttribute>());
        Assert.Equal("Enterprise Admin", authorize.Roles);
        Assert.NotNull(method.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
    }

    private static void SetActor(ControllerBase controller, Guid actorId)
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, actorId.ToString())
                ],
                authenticationType: "test"))
            }
        };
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

    private sealed class StubUserCommandService : IUserCommandService
    {
        public AssignableUserRole? LastRole { get; private set; }
        public Guid? LastActorId { get; private set; }

        public Task<UserRoleChangeError?> UpdateRoleAsync(
            Guid userId,
            AssignableUserRole role,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            LastRole = role;
            LastActorId = actorId;
            return Task.FromResult<UserRoleChangeError?>(null);
        }
    }

    private sealed class StubEnterpriseStatusCommandService
        : IEnterpriseStatusCommandService
    {
        public MeterStatus? LastMeterStatus { get; private set; }
        public bool? LastUserIsActive { get; private set; }
        public Guid? LastActorId { get; private set; }

        public Task<bool> UpdateMeterStatusAsync(
            Guid meterId,
            MeterStatus status,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            LastMeterStatus = status;
            LastActorId = actorId;
            return Task.FromResult(true);
        }

        public Task<bool> UpdateUserStatusAsync(
            Guid userId,
            bool isActive,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            LastUserIsActive = isActive;
            LastActorId = actorId;
            return Task.FromResult(true);
        }
    }

    private sealed class StubMeterCommandService : IMeterCommandService
    {
        public Task<MeterCommandResult> CreateAsync(
            MeterMutationDto mutation,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new MeterCommandResult(null, null));
        }

        public Task<MeterCommandResult> UpdateAsync(
            Guid meterId,
            MeterUpdateDto mutation,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new MeterCommandResult(null, null));
        }
    }
}
