using System.Text.Json;
using ScoutMetrics.Api.Configuration;

namespace ScoutMetrics.Api.Services.FootballApi;

public class FootballApiService : IFootballApiService
{
    // All 5 major leagues. The PlayerService checks the DB cache first,
    // so API calls only happen for players not yet stored locally.
    private static readonly int[] LeagueIds = [39, 140, 78, 135, 61];

    // Maximum pages to fetch per search to avoid runaway quota usage.
    private const int MaxSearchPages = 5;

    private readonly HttpClient _httpClient;
    private readonly ILogger<FootballApiService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public FootballApiService(HttpClient httpClient, ILogger<FootballApiService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<(IReadOnlyList<FootballApiPlayer> Players, bool RateLimited)> SearchPlayersAsync(string name, CancellationToken ct = default)
    {
        // First: unscoped call with full pagination — no league param — to minimise API quota usage.
        var unscopedBaseUrl = $"players?search={Uri.EscapeDataString(name)}&season={SeasonConfig.DefaultSeason}";
        var (unscopedList, unscopedRateLimited) = await FetchAllPagesAsync(unscopedBaseUrl, ct);

        if (unscopedRateLimited)
        {
            _logger.LogWarning("Rate limited (429) on unscoped search for '{Name}'", name);
            return (Array.Empty<FootballApiPlayer>(), true);
        }

        if (unscopedList.Count > 0)
        {
            unscopedList.Sort((a, b) => string.Compare(a.Player?.Name, b.Player?.Name, StringComparison.OrdinalIgnoreCase));
            return (unscopedList, false);
        }

        // Unscoped returned zero results and was not rate-limited — fall back to per-league loop.
        _logger.LogInformation("Unscoped search returned 0 results for '{Name}', falling back to per-league search", name);

        var seen = new HashSet<int>();
        var combined = new List<FootballApiPlayer>();

        for (int i = 0; i < LeagueIds.Length; i++)
        {
            var leagueId = LeagueIds[i];

            if (i > 0)
                await Task.Delay(200, ct);

            var leagueBaseUrl = $"players?search={Uri.EscapeDataString(name)}&league={leagueId}&season={SeasonConfig.DefaultSeason}";
            var (list, rateLimited) = await FetchAllPagesAsync(leagueBaseUrl, ct);

            if (rateLimited)
            {
                _logger.LogWarning("Rate limited (429) on league {LeagueId} during fallback search — aborting loop", leagueId);
                // If we already have some results from earlier leagues, return those.
                // If we have none, surface the rate-limit flag so the caller can serve the cache.
                if (combined.Count > 0)
                    return (combined, false);
                return (Array.Empty<FootballApiPlayer>(), true);
            }

            foreach (var player in list)
            {
                if (player.Player != null && seen.Add(player.Player.Id))
                    combined.Add(player);
            }
        }

        combined.Sort((a, b) => string.Compare(a.Player?.Name, b.Player?.Name, StringComparison.OrdinalIgnoreCase));
        return (combined, false);
    }

    public async Task<FootballApiPlayer?> GetPlayerAsync(int externalId, int season, CancellationToken ct = default)
    {
        var (list, rateLimited) = await FetchPlayersWithStatusAsync(
            $"players?id={externalId}&season={season}", ct);

        if (rateLimited)
        {
            _logger.LogWarning("Rate limited (429) fetching player {ExternalId} — returning null", externalId);
            return null;
        }

        return list.Count > 0 ? list[0] : null;
    }

    /// <summary>
    /// Fetches all pages for a given base URL (without &amp;page= parameter).
    /// Stops at <see cref="MaxSearchPages"/> pages to protect quota.
    /// Returns (combinedList, rateLimited).
    /// </summary>
    private async Task<(List<FootballApiPlayer> Players, bool RateLimited)> FetchAllPagesAsync(
        string baseUrl, CancellationToken ct)
    {
        var combined = new List<FootballApiPlayer>();

        for (int page = 1; page <= MaxSearchPages; page++)
        {
            var url = $"{baseUrl}&page={page}";
            var (envelope, rateLimited) = await FetchEnvelopeWithStatusAsync(url, ct);

            if (rateLimited)
                return (combined, true);

            if (envelope == null)
                break;

            combined.AddRange(envelope.Response);

            // Stop if this is the last page
            if (envelope.Paging == null || page >= envelope.Paging.Total)
                break;

            // Small delay between page requests to be respectful of rate limits
            if (page < MaxSearchPages)
                await Task.Delay(100, ct);
        }

        return (combined, false);
    }

    private async Task<(List<FootballApiPlayer> Players, bool RateLimited)> FetchPlayersWithStatusAsync(
        string relativeUrl, CancellationToken ct)
    {
        var (envelope, rateLimited) = await FetchEnvelopeWithStatusAsync(relativeUrl, ct);
        if (rateLimited)
            return (new List<FootballApiPlayer>(), true);
        return (envelope?.Response ?? new List<FootballApiPlayer>(), false);
    }

    private async Task<(FootballApiResponse<FootballApiPlayer>? Envelope, bool RateLimited)> FetchEnvelopeWithStatusAsync(
        string relativeUrl, CancellationToken ct)
    {
        try
        {
            var response = await _httpClient.GetAsync(relativeUrl, ct);

            if ((int)response.StatusCode == 429)
                return (null, true);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("API-Football returned {StatusCode} for {Url}", response.StatusCode, relativeUrl);
                return (null, false);
            }

            var content = await response.Content.ReadAsStringAsync(ct);
            var envelope = JsonSerializer.Deserialize<FootballApiResponse<FootballApiPlayer>>(content, JsonOptions);

            if (envelope == null)
            {
                _logger.LogWarning("Failed to deserialize response from {Url}", relativeUrl);
                return (null, false);
            }

            var hasErrors = (envelope.Errors.ValueKind == JsonValueKind.Object &&
                             envelope.Errors.EnumerateObject().Any()) ||
                            (envelope.Errors.ValueKind == JsonValueKind.Array &&
                             envelope.Errors.GetArrayLength() > 0);

            if (hasErrors)
            {
                _logger.LogWarning("API-Football error response for {Url}: {Errors}", relativeUrl, envelope.Errors.ToString());
                return (null, false);
            }

            return (envelope, false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception fetching from API-Football: {Url}", relativeUrl);
            return (null, false);
        }
    }
}
