using MDMS.Application.Features.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers.Enterprise;

[ApiController]
[Route("api/settings")]
public sealed class EnterpriseSettingsController(
    IEnterpriseSettingsService enterpriseSettingsService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<EnterpriseSettingsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EnterpriseSettingsDto>> Get(
        CancellationToken cancellationToken)
    {
        var settings = await enterpriseSettingsService.GetAsync(cancellationToken);
        if (settings is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Enterprise settings not found"
            });
        }

        return Ok(settings);
    }

    [HttpPut]
    [Authorize(Roles = "Enterprise Admin")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType<EnterpriseSettingsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EnterpriseSettingsDto>> Update(
        [FromBody] EnterpriseSettingsUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var settings = await enterpriseSettingsService.UpdateAsync(
            request.ToDto(),
            cancellationToken);
        if (settings is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Enterprise settings not found"
            });
        }

        return Ok(settings);
    }
}
