using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ScoutMetrics.Api.Services.Comparison;
using ScoutMetrics.Api.Services.Comparison.Dtos;

namespace ScoutMetrics.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ComparisonController : ControllerBase
{
    private readonly IComparisonService _comparisonService;

    public ComparisonController(IComparisonService comparisonService)
    {
        _comparisonService = comparisonService;
    }

    [HttpGet]
    [EnableRateLimiting("standard")]
    [ProducesResponseType(typeof(ComparisonDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Compare([FromQuery] int? playerA, [FromQuery] int? playerB, CancellationToken ct)
    {
        if (playerA == null || playerB == null)
            return BadRequest(new { error = "Both playerA and playerB query parameters are required." });

        if (playerA == playerB)
            return BadRequest(new { error = "playerA and playerB must be different players." });

        var result = await _comparisonService.ComparePlayersAsync(playerA.Value, playerB.Value, ct);
        if (result == null)
            return NotFound(new { error = "One or both players could not be found." });

        return Ok(result);
    }
}
