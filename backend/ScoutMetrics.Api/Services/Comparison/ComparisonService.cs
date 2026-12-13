using ScoutMetrics.Api.Services.Comparison.Dtos;
using ScoutMetrics.Api.Services.Players;

namespace ScoutMetrics.Api.Services.Comparison;

public class ComparisonService : IComparisonService
{
    private readonly IPlayerService _playerService;

    public ComparisonService(IPlayerService playerService)
    {
        _playerService = playerService;
    }

    public async Task<ComparisonDto?> ComparePlayersAsync(int externalIdA, int externalIdB, CancellationToken ct = default)
    {
        // Sequential — PlayerService uses a scoped DbContext which is not thread-safe.
        // The latency difference vs parallel is negligible since results are served from DB cache.
        var a = await _playerService.GetPlayerProfileAsync(externalIdA, ct);
        var b = await _playerService.GetPlayerProfileAsync(externalIdB, ct);

        if (a == null || b == null)
            return null;

        return new ComparisonDto(a, b);
    }
}
