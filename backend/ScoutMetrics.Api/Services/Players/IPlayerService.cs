using ScoutMetrics.Api.Services.Players.Dtos;

namespace ScoutMetrics.Api.Services.Players;

public interface IPlayerService
{
    Task<PlayerSearchResultDto[]> SearchPlayersAsync(string query, CancellationToken ct = default);
    Task<PlayerProfileDto?> GetPlayerProfileAsync(int externalPlayerId, CancellationToken ct = default);
    Task<PlayerProfileDto[]> GetFeaturedPlayersAsync(IEnumerable<int> externalPlayerIds, CancellationToken ct = default);
}
