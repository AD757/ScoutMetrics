using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ScoutMetrics.Api.Services.Players;
using ScoutMetrics.Api.Services.Players.Dtos;

namespace ScoutMetrics.Api.Controllers;

/// <summary>
/// Endpoints for searching and retrieving player data.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class PlayersController : ControllerBase
{
    private readonly IPlayerService _playerService;

    public PlayersController(IPlayerService playerService)
    {
        _playerService = playerService;
    }

    /// <summary>
    /// Search for players by name. Accepts ?search= or ?q= as the query parameter.
    /// </summary>
    [HttpGet]
    [EnableRateLimiting("search")]
    [ProducesResponseType(typeof(PlayerSearchResultDto[]), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search([FromQuery] string? search, [FromQuery] string? q, CancellationToken ct)
    {
        var query = !string.IsNullOrWhiteSpace(q) ? q : search;

        if (string.IsNullOrWhiteSpace(query) || query.Length < 4)
            return BadRequest(new { error = "search query must be at least 4 characters" });

        if (query.Length > 100)
            return BadRequest(new { error = "search query must be at most 100 characters" });

        var results = await _playerService.SearchPlayersAsync(query, ct);
        return Ok(results);
    }

    /// <summary>
    /// Get profiles for a list of featured players by their external IDs.
    /// </summary>
    [HttpGet("featured")]
    [EnableRateLimiting("standard")]
    [ProducesResponseType(typeof(PlayerProfileDto[]), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFeatured([FromQuery] string? ids, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(ids))
            return Ok(Array.Empty<PlayerProfileDto>());

        var externalIds = ids
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var n) ? (int?)n : null)
            .Where(n => n.HasValue)
            .Select(n => n!.Value)
            .ToList();

        var profiles = await _playerService.GetFeaturedPlayersAsync(externalIds, ct);
        return Ok(profiles);
    }

    /// <summary>
    /// Get a full player profile by external player ID.
    /// </summary>
    [HttpGet("{id:int}")]
    [EnableRateLimiting("standard")]
    [ProducesResponseType(typeof(PlayerProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProfile(int id, CancellationToken ct)
    {
        var profile = await _playerService.GetPlayerProfileAsync(id, ct);
        if (profile == null)
            return NotFound(new { error = $"Player with external ID {id} not found" });

        return Ok(profile);
    }
}
