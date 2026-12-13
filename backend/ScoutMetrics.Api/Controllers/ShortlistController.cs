using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ScoutMetrics.Api.Services.Shortlist;
using ScoutMetrics.Api.Services.Shortlist.Dtos;

namespace ScoutMetrics.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ShortlistController : ControllerBase
{
    private readonly IShortlistService _shortlistService;

    public ShortlistController(IShortlistService shortlistService)
    {
        _shortlistService = shortlistService;
    }

    [HttpGet]
    [EnableRateLimiting("standard")]
    [ProducesResponseType(typeof(ShortlistEntryDto[]), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetShortlist(CancellationToken ct)
    {
        var entries = await _shortlistService.GetShortlistAsync(ct);
        return Ok(entries);
    }

    [HttpPost]
    [EnableRateLimiting("standard")]
    [ProducesResponseType(typeof(ShortlistEntryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddToShortlist([FromBody] AddToShortlistRequest request, CancellationToken ct)
    {
        var result = await _shortlistService.AddToShortlistAsync(request, ct);
        if (result is null)
            return NotFound(new { error = $"Player with external ID {request.ExternalPlayerId} could not be found or fetched." });

        var (entry, conflict) = result.Value;
        if (conflict)
            return Conflict(new { error = "Player is already on the shortlist." });

        return StatusCode(StatusCodes.Status201Created, entry);
    }

    [HttpDelete("{id:int}")]
    [EnableRateLimiting("standard")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveFromShortlist(int id, CancellationToken ct)
    {
        var removed = await _shortlistService.RemoveFromShortlistAsync(id, ct);
        if (!removed)
            return NotFound(new { error = $"Shortlist entry {id} not found." });

        return NoContent();
    }

    [HttpPatch("{id:int}/note")]
    [EnableRateLimiting("standard")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateNote(int id, [FromBody] UpdateNoteRequest request, CancellationToken ct)
    {
        var updated = await _shortlistService.UpdateNoteAsync(id, request.Note, ct);
        if (!updated)
            return NotFound(new { error = $"Shortlist entry {id} not found." });

        return Ok();
    }
}
