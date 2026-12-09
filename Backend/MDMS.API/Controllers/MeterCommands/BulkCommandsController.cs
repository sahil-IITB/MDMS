using System.Security.Claims;
using MDMS.Application.Features.BulkCommands;
using MDMS.Infrastructure.Features.BulkCommands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MDMS.API.Controllers.MeterCommands;

[ApiController]
[Authorize(Roles = "Zone Admin,Enterprise Admin")]
[Route("api/meter-commands")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BulkCommandsController(BulkCommandService service) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool Enterprise => User.IsInRole("Enterprise Admin");

    [HttpGet("meters")]
    public async Task<IActionResult> Meters([FromQuery] string? search, CancellationToken cancellationToken)
    {
        var meters = service.EligibleMeters(UserId, Enterprise);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            meters = meters.Where(meter => meter.MeterNumber.ToLower().Contains(term));
        }

        return Ok(await meters.OrderBy(meter => meter.MeterNumber).Take(100)
            .Select(meter => new CommandMeter(meter.Id, meter.MeterNumber)).ToListAsync(cancellationToken));
    }

    [HttpPost("bulk")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BulkCommandInput input, CancellationToken cancellationToken)
    {
        var id = await service.CreateAsync(UserId, Enterprise, input, cancellationToken);
        return id is Guid requestId ? AcceptedAtAction(nameof(Get), new { requestId }, new { id = requestId })
            : BadRequest(new ProblemDetails { Detail = "Select 1–100 distinct, active meters in your permitted zones and a supported command." });
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var requests = await service.Requests(UserId, Enterprise).AsNoTracking().Include(item => item.Commands)
            .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id).Take(30).ToListAsync(cancellationToken);
        return Ok(requests.Select(BulkCommandService.Summarize));
    }

    [HttpGet("{requestId:guid}")]
    public async Task<IActionResult> Get(Guid requestId, CancellationToken cancellationToken)
    {
        var request = await service.Requests(UserId, Enterprise).AsNoTracking().Include(item => item.Commands)
            .SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        return request is null ? NotFound() : Ok(BulkCommandService.Summarize(request));
    }

    [HttpGet("{requestId:guid}/commands")]
    public async Task<IActionResult> Commands(Guid requestId, CancellationToken cancellationToken)
    {
        var query = service.Requests(UserId, Enterprise).AsNoTracking().Where(item => item.Id == requestId);
        if (!await query.AnyAsync(cancellationToken)) return NotFound();
        return Ok(await query.SelectMany(item => item.Commands).OrderBy(item => item.Meter.MeterNumber)
            .Select(item => new MeterCommandResult(item.Id, item.Meter.MeterNumber, item.Status.ToString(),
                item.Result, item.CompletedAt)).ToListAsync(cancellationToken));
    }
}
