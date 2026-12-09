using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using MDMS.Application.Features.Billing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers.Enterprise;

[ApiController]
[Authorize(Roles = "Enterprise Admin")]
[Route("api/billing")]
public sealed class EnterpriseBillingController(IBillingService billingService) : ControllerBase
{
    [HttpPost("monthly")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<MonthlyBillGenerationResult>> GenerateMonthlyBills(
        [FromBody] GenerateMonthlyBillsRequest request,
        CancellationToken cancellationToken)
    {
        if (!DateOnly.TryParseExact(
                request.Month,
                "yyyy-MM",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var billingMonth))
        {
            ModelState.AddModelError(nameof(request.Month), "Month must use the yyyy-MM format.");
            return ValidationProblem(ModelState);
        }

        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
        {
            return Unauthorized();
        }

        var result = await billingService.GenerateMonthlyBillsAsync(
            new DateOnly(billingMonth.Year, billingMonth.Month, 1),
            actorId,
            cancellationToken,
            request.MeterId);
        return Ok(result);
    }
}

public sealed class GenerateMonthlyBillsRequest
{
    [Required]
    [StringLength(7, MinimumLength = 7)]
    public string Month { get; init; } = string.Empty;
    public Guid? MeterId { get; init; }
}
