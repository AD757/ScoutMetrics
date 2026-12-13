namespace ScoutMetrics.Api.Services.FootballApi;

public interface IFootballApiService
{
    Task<(IReadOnlyList<FootballApiPlayer> Players, bool RateLimited)> SearchPlayersAsync(string name, CancellationToken ct = default);
    Task<FootballApiPlayer?> GetPlayerAsync(int externalId, int season, CancellationToken ct = default);
}
