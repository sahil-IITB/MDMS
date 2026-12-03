using System.Reflection;
using System.Security.Claims;
using MDMS.API.Controllers.Enterprise;
using MDMS.Application.Features.Alerts;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Tests;

public sealed class EnterpriseAlertsControllerTests
{
    [Fact]
    public async Task GetAlerts_MapsUnresolvedAndSeverityFilters()
    {
        var service = new StubAlertQueryService();
        var controller = new EnterpriseAlertsController(service, new StubAlertCommandService());

        var result = await controller.GetAlerts(
            new EnterpriseListRequest
            {
                Severity = "critical",
                Status = "unresolved",
                SortBy = "createdAt"
            },
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.NotNull(service.LastQuery);
        Assert.Equal(AlertSeverity.Critical, service.LastQuery.Severity);
        Assert.Null(service.LastQuery.Status);
        Assert.True(service.LastQuery.ExcludeResolved);
        Assert.Equal(AlertSortField.CreatedAt, service.LastQuery.SortBy);
    }

    [Fact]
    public async Task GetAlerts_RejectsUnsupportedSeverity()
    {
        var service = new StubAlertQueryService();
        var controller = new EnterpriseAlertsController(service, new StubAlertCommandService());

        var result = await controller.GetAlerts(
            new EnterpriseListRequest
            {
                Severity = "Urgent",
                SortBy = "createdAt"
            },
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Null(service.LastQuery);
    }

    [Fact]
    public async Task UpdateAlertStatus_MapsAllowedStatusAndRejectsOpenStatus()
    {
        var actorId = Guid.NewGuid();
        var commandService = new StubAlertCommandService();
        var controller = new EnterpriseAlertsController(
            new StubAlertQueryService(),
            commandService);
        SetActor(controller, actorId);

        var result = await controller.UpdateAlertStatus(
            Guid.NewGuid(),
            new AlertStatusUpdateRequest { Status = "acknowledged" },
            CancellationToken.None);
        var invalidResult = await controller.UpdateAlertStatus(
            Guid.NewGuid(),
            new AlertStatusUpdateRequest { Status = "Open" },
            CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(AlertStatus.Acknowledged, commandService.LastStatus);
        Assert.Equal(actorId, commandService.LastActorId);
        Assert.IsType<BadRequestObjectResult>(invalidResult);
        Assert.Equal(AlertStatus.Acknowledged, commandService.LastStatus);
    }

    [Fact]
    public async Task UpdateAlertStatus_MapsMissingAlertsAndInvalidTransitions()
    {
        var commandService = new StubAlertCommandService
        {
            Result = new AlertCommandResult(AlertCommandError.AlertNotFound)
        };
        var controller = new EnterpriseAlertsController(
            new StubAlertQueryService(),
            commandService);
        SetActor(controller, Guid.NewGuid());

        var missingResult = await controller.UpdateAlertStatus(
            Guid.NewGuid(),
            new AlertStatusUpdateRequest { Status = "Resolved" },
            CancellationToken.None);
        commandService.Result =
            new AlertCommandResult(AlertCommandError.InvalidStatusTransition);
        var invalidTransitionResult = await controller.UpdateAlertStatus(
            Guid.NewGuid(),
            new AlertStatusUpdateRequest { Status = "Resolved" },
            CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(missingResult);
        Assert.IsType<ConflictObjectResult>(invalidTransitionResult);
    }

    [Fact]
    public void AlertStatusEndpoint_RequiresEnterpriseAdminAndAntiforgery()
    {
        var method = typeof(EnterpriseAlertsController)
            .GetMethod(nameof(EnterpriseAlertsController.UpdateAlertStatus));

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

    private sealed class StubAlertQueryService : IAlertQueryService
    {
        public AlertListQuery? LastQuery { get; private set; }

        public Task<PagedResultDto<AlertDto>> GetAlertsAsync(
            AlertListQuery query,
            CancellationToken cancellationToken = default)
        {
            LastQuery = query;
            return Task.FromResult(new PagedResultDto<AlertDto>([], 0));
        }
    }

    private sealed class StubAlertCommandService : IAlertCommandService
    {
        public AlertStatus? LastStatus { get; private set; }
        public Guid? LastActorId { get; private set; }
        public AlertCommandResult Result { get; set; } = new(null);

        public Task<AlertCommandResult> UpdateStatusAsync(
            Guid alertId,
            AlertStatus status,
            Guid actorId,
            CancellationToken cancellationToken = default)
        {
            LastStatus = status;
            LastActorId = actorId;
            return Task.FromResult(Result);
        }
    }
}
