using Microsoft.EntityFrameworkCore;
using Npgsql;
using ScoutMetrics.Api.Configuration;
using ScoutMetrics.Api.Data;
using ScoutMetrics.Api.Data.Entities;
using ScoutMetrics.Api.Services.FootballApi;
using ScoutMetrics.Api.Services.Players.Dtos;

namespace ScoutMetrics.Api.Services.Players;

public class PlayerService : IPlayerService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromDays(7);

    private readonly IFootballApiService _footballApi;
    private readonly AppDbContext _db;
    private readonly ILogger<PlayerService> _logger;

    public PlayerService(IFootballApiService footballApi, AppDbContext db, ILogger<PlayerService> logger)
    {
        _footballApi = footballApi;
        _db = db;
        _logger = logger;
    }

    public async Task<PlayerSearchResultDto[]> SearchPlayersAsync(string query, CancellationToken ct = default)
    {
        var queryLower = query.ToLower();
        var dbPlayers = await _db.Players
            .Where(p => p.Name.ToLower().Contains(queryLower))
            .Take(20)
            .ToListAsync(ct);

        if (dbPlayers.Count > 0)
        {
            var playerIds = dbPlayers.Select(p => p.Id).ToList();
            // Load all stats for these players (all seasons) so we can fall back to the
            // most recent available season when no DefaultSeason stats exist yet.
            var allCachedStats = await _db.PlayerSeasonStatistics
                .Include(s => s.Club)
                .Where(s => playerIds.Contains(s.PlayerId))
                .ToListAsync(ct);

            return dbPlayers.Select(p =>
            {
                var playerStats = allCachedStats.Where(s => s.PlayerId == p.Id).ToList();
                // Prefer DefaultSeason by explicit league priority, then appearances as tiebreaker;
                // fall back to most recent season.
                var stat = playerStats
                    .Where(s => s.Season == SeasonConfig.DefaultSeason)
                    .OrderBy(s => GetLeaguePriority(s.League))
                    .ThenByDescending(s => s.Appearances ?? -1)
                    .FirstOrDefault()
                    ?? playerStats.OrderByDescending(s => s.Season).ThenBy(s => GetLeaguePriority(s.League)).ThenByDescending(s => s.Appearances ?? -1).FirstOrDefault();
                return new PlayerSearchResultDto
                {
                    ExternalPlayerId = p.ExternalPlayerId,
                    Name = p.Name,
                    Nationality = p.Nationality,
                    Position = p.Position,
                    PhotoUrl = p.PhotoUrl,
                    ClubName = stat?.Club?.Name,
                    ClubLogoUrl = stat?.Club?.LogoUrl,
                    Season = stat?.Season ?? SeasonConfig.DefaultSeason
                };
            }).ToArray();
        }

        var (apiResults, rateLimited) = await _footballApi.SearchPlayersAsync(query, ct);

        if (rateLimited)
        {
            _logger.LogWarning("SearchPlayersAsync: API rate-limited for '{Query}', returning DB cache (may be empty)", query);
            return Array.Empty<PlayerSearchResultDto>();
        }

        if (apiResults.Count > 0)
        {
            foreach (var apiPlayer in apiResults)
            {
                try { await UpsertPlayerAsync(apiPlayer, ct); }
                catch (Exception ex) { _logger.LogError(ex, "Failed to upsert player {PlayerId}", apiPlayer.Player?.Id); }
            }
            return apiResults.Select(p => MapToSearchResultDto(p)).ToArray();
        }

        _logger.LogWarning("SearchPlayersAsync: no results from API or cache for '{Query}'", query);
        return Array.Empty<PlayerSearchResultDto>();
    }

    public async Task<PlayerProfileDto?> GetPlayerProfileAsync(int externalPlayerId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var cutoff = now - CacheDuration;

        var cached = await _db.Players
            .FirstOrDefaultAsync(p => p.ExternalPlayerId == externalPlayerId, ct);

        if (cached != null)
        {
            if (cached.UpdatedAt > cutoff)
            {
                // Prefer DefaultSeason stats; fall back to the most recent season available.
                var allCachedStats = await _db.PlayerSeasonStatistics
                    .Include(s => s.Club)
                    .Where(s => s.PlayerId == cached.Id)
                    .ToListAsync(ct);

                var cachedStat = allCachedStats
                    .Where(s => s.Season == SeasonConfig.DefaultSeason)
                    .OrderBy(s => GetLeaguePriority(s.League))
                    .ThenByDescending(s => s.Appearances ?? -1)
                    .FirstOrDefault()
                    ?? allCachedStats.OrderByDescending(s => s.Season).ThenBy(s => GetLeaguePriority(s.League)).ThenByDescending(s => s.Appearances ?? -1).FirstOrDefault();

                return MapToProfileDtoFromDb(cached, cachedStat);
            }

            var refreshed = await _footballApi.GetPlayerAsync(externalPlayerId, SeasonConfig.DefaultSeason, ct);
            if (refreshed != null)
            {
                await UpsertPlayerHandlingRaceAsync(refreshed, externalPlayerId, ct);
                return MapToProfileDto(refreshed);
            }

            _logger.LogWarning("API returned null for player {ExternalPlayerId} — serving stale cache", externalPlayerId);
            // Same fallback for stale cache: prefer DefaultSeason, else most recent.
            var allStaleStats = await _db.PlayerSeasonStatistics
                .Include(s => s.Club)
                .Where(s => s.PlayerId == cached.Id)
                .ToListAsync(ct);

            var staleStat = allStaleStats
                .Where(s => s.Season == SeasonConfig.DefaultSeason)
                .OrderBy(s => GetLeaguePriority(s.League))
                .ThenByDescending(s => s.Appearances ?? -1)
                .FirstOrDefault()
                ?? allStaleStats.OrderByDescending(s => s.Season).ThenBy(s => GetLeaguePriority(s.League)).ThenByDescending(s => s.Appearances ?? -1).FirstOrDefault();

            return MapToProfileDtoFromDb(cached, staleStat);
        }

        var apiPlayer = await _footballApi.GetPlayerAsync(externalPlayerId, SeasonConfig.DefaultSeason, ct);
        if (apiPlayer == null)
            return null;

        await UpsertPlayerHandlingRaceAsync(apiPlayer, externalPlayerId, ct);
        return MapToProfileDto(apiPlayer);
    }

    public async Task<PlayerProfileDto[]> GetFeaturedPlayersAsync(IEnumerable<int> externalPlayerIds, CancellationToken ct = default)
    {
        var results = new List<PlayerProfileDto>();
        foreach (var id in externalPlayerIds)
        {
            var profile = await GetPlayerProfileAsync(id, ct);
            if (profile != null)
                results.Add(profile);
        }
        return results.ToArray();
    }

    private async Task UpsertPlayerHandlingRaceAsync(FootballApiPlayer apiPlayer, int externalPlayerId, CancellationToken ct)
    {
        try
        {
            await UpsertPlayerAsync(apiPlayer, ct);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
            when (ex.InnerException is PostgresException pg && pg.SqlState == "23505")
        {
            _logger.LogWarning(
                "Concurrent upsert race for player {ExternalPlayerId}: row already inserted by another request",
                externalPlayerId);
            // The first writer inserted the row; re-fetch it and return without rethrowing
            await _db.Players
                .FirstOrDefaultAsync(p => p.ExternalPlayerId == externalPlayerId, ct);
        }
    }

    private async Task UpsertPlayerAsync(FootballApiPlayer apiPlayer, CancellationToken ct)
    {
        var info = apiPlayer.Player;
        if (info == null) return;

        var now = DateTime.UtcNow;
        var cutoff = now - CacheDuration;

        var player = await _db.Players
            .FirstOrDefaultAsync(p => p.ExternalPlayerId == info.Id, ct);

        if (player == null)
        {
            player = new Player { ExternalPlayerId = info.Id };
            _db.Players.Add(player);
        }

        if (player.Id == 0 || player.UpdatedAt <= cutoff)
        {
            var firstStat = apiPlayer.Statistics.FirstOrDefault();
            player.Name = info.Name ?? string.Empty;
            player.FirstName = info.Firstname ?? string.Empty;
            player.LastName = info.Lastname ?? string.Empty;
            player.Nationality = info.Nationality ?? string.Empty;
            player.Position = firstStat?.Games?.Position ?? string.Empty;
            player.PhotoUrl = info.Photo ?? string.Empty;
            player.Height = info.Height ?? string.Empty;
            player.Weight = info.Weight ?? string.Empty;
            player.DateOfBirth = ParseDateOnly(info.Birth?.Date);
            player.UpdatedAt = now;
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
            when (ex.InnerException is PostgresException pg && pg.SqlState == "23505")
        {
            // Another concurrent request already inserted this player row; re-fetch and continue
            _db.ChangeTracker.Clear();
            var refetched = await _db.Players.FirstOrDefaultAsync(p => p.ExternalPlayerId == info.Id, ct);
            if (refetched == null) throw;
            player = refetched;
        }

        // Upsert Club and stats — save each stat row individually so a race on one
        // doesn't roll back all the others.
        foreach (var stat in apiPlayer.Statistics)
        {
            if (stat.Team?.Id == null) continue;

            var club = await _db.Clubs.FirstOrDefaultAsync(c => c.ExternalClubId == stat.Team.Id.Value, ct);
            if (club == null)
            {
                club = new Club
                {
                    ExternalClubId = stat.Team.Id.Value,
                    Name = stat.Team.Name ?? string.Empty,
                    LogoUrl = stat.Team.Logo ?? string.Empty
                };
                _db.Clubs.Add(club);
                try
                {
                    await _db.SaveChangesAsync(ct);
                }
                catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
                    when (ex.InnerException is PostgresException pg && pg.SqlState == "23505")
                {
                    _db.ChangeTracker.Clear();
                    var refetchedClub = await _db.Clubs.FirstOrDefaultAsync(c => c.ExternalClubId == stat.Team.Id.Value, ct);
                    if (refetchedClub == null) throw;
                    club = refetchedClub;
                    // Re-fetch player too — ChangeTracker.Clear() detached it
                    player = await _db.Players.FirstOrDefaultAsync(p => p.ExternalPlayerId == info.Id, ct) ?? player;
                }
            }

            var season = stat.League?.Season ?? SeasonConfig.DefaultSeason;
            var leagueName = stat.League?.Name ?? string.Empty;

            // Use (PlayerId, Season, League) — matching the unique constraint — to find the existing row.
            var existingStat = await _db.PlayerSeasonStatistics
                .FirstOrDefaultAsync(s => s.PlayerId == player.Id && s.Season == season && s.League == leagueName, ct)
                ?? await _db.PlayerSeasonStatistics
                .FirstOrDefaultAsync(s => s.PlayerId == player.Id && s.ClubId == club.Id && s.Season == season, ct);

            if (existingStat == null)
            {
                existingStat = new PlayerSeasonStatistic
                {
                    PlayerId = player.Id,
                    ClubId = club.Id,
                    Season = season
                };
                _db.PlayerSeasonStatistics.Add(existingStat);
            }
            else
            {
                existingStat.ClubId = club.Id;
            }

            existingStat.League = leagueName;
            existingStat.Appearances = stat.Games?.Appearences;
            existingStat.Goals = stat.Goals?.Total;
            existingStat.Assists = stat.Goals?.Assists;
            existingStat.MinutesPlayed = stat.Games?.Minutes;
            existingStat.YellowCards = stat.Cards?.Yellow;
            existingStat.RedCards = stat.Cards?.Red;
            existingStat.UpdatedAt = DateTime.UtcNow;
            existingStat.Rating = stat.Games?.Rating;
            var shotsTotal = stat.Shots?.Total;
            var keyPasses = stat.Passes?.Key;
            var dribbleSuccess = stat.Dribbles?.Success;
            var dribbleAttempts = stat.Dribbles?.Attempts;
            existingStat.ShotsTotalPerGame = (shotsTotal.HasValue && existingStat.Appearances is > 0)
                ? Math.Round((double)shotsTotal.Value / existingStat.Appearances!.Value, 2) : null;
            existingStat.KeyPassesPerGame = (keyPasses.HasValue && existingStat.Appearances is > 0)
                ? Math.Round((double)keyPasses.Value / existingStat.Appearances!.Value, 2) : null;
            existingStat.DribbleSuccessRate = (dribbleSuccess.HasValue && dribbleAttempts is > 0)
                ? Math.Round((double)dribbleSuccess.Value / dribbleAttempts.Value * 100, 1) : null;

            // Save each stat row individually — a race on one league row must not
            // roll back the other league rows for the same player.
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
                when (ex.InnerException is PostgresException pg && pg.SqlState == "23505")
            {
                _logger.LogWarning(
                    "Concurrent upsert race on stat row for player {PlayerId} season {Season} league {League} — discarding duplicate",
                    player.ExternalPlayerId, season, leagueName);
                _db.ChangeTracker.Clear();
                // Re-attach the player so subsequent stat rows in the loop can reference player.Id
                player = await _db.Players.FirstOrDefaultAsync(p => p.ExternalPlayerId == info.Id, ct) ?? player;
            }
        }
    }

    private static PlayerSearchResultDto MapToSearchResultDto(FootballApiPlayer apiPlayer)
    {
        var info = apiPlayer.Player;
        var bestStat = apiPlayer.Statistics
            .OrderBy(s => GetLeaguePriority(s.League?.Name))
            .ThenByDescending(s => s.Games?.Appearences ?? -1)
            .FirstOrDefault();
        return new PlayerSearchResultDto
        {
            ExternalPlayerId = info.Id,
            Name = info.Name ?? string.Empty,
            Nationality = info.Nationality,
            Position = bestStat?.Games?.Position,
            PhotoUrl = info.Photo,
            ClubName = bestStat?.Team?.Name,
            ClubLogoUrl = bestStat?.Team?.Logo,
            Season = bestStat?.League?.Season ?? SeasonConfig.DefaultSeason
        };
    }

    private static PlayerProfileDto MapToProfileDto(FootballApiPlayer apiPlayer)
    {
        var info = apiPlayer.Player;

        // Apply the same league priority used for DB-cached stats so we never accidentally
        // return World Cup / Champions League / friendly data instead of the domestic league row.
        var bestStat = apiPlayer.Statistics
            .OrderBy(s => GetLeaguePriority(s.League?.Name))
            .ThenByDescending(s => s.Games?.Appearences ?? -1)
            .FirstOrDefault();

        var appearances = bestStat?.Games?.Appearences;
        var shotsTotal = bestStat?.Shots?.Total;
        var keyPasses = bestStat?.Passes?.Key;
        var dribbleSuccess = bestStat?.Dribbles?.Success;
        var dribbleAttempts = bestStat?.Dribbles?.Attempts;

        return new PlayerProfileDto
        {
            ExternalPlayerId = info.Id,
            Name = info.Name ?? string.Empty,
            FirstName = info.Firstname,
            LastName = info.Lastname,
            Age = info.Age,
            DateOfBirth = info.Birth?.Date,
            Nationality = info.Nationality,
            Position = bestStat?.Games?.Position,
            PhotoUrl = info.Photo,
            Height = info.Height,
            Weight = info.Weight,
            ClubName = bestStat?.Team?.Name,
            ClubLogoUrl = bestStat?.Team?.Logo,
            League = bestStat?.League?.Name,
            Season = bestStat?.League?.Season ?? SeasonConfig.DefaultSeason,
            Appearances = appearances,
            Goals = bestStat?.Goals?.Total,
            Assists = bestStat?.Goals?.Assists,
            MinutesPlayed = bestStat?.Games?.Minutes,
            YellowCards = bestStat?.Cards?.Yellow,
            RedCards = bestStat?.Cards?.Red,
            Rating = bestStat?.Games?.Rating,
            ShotsTotalPerGame = (shotsTotal.HasValue && appearances is > 0)
                ? Math.Round((double)shotsTotal.Value / appearances.Value, 2) : null,
            KeyPassesPerGame = (keyPasses.HasValue && appearances is > 0)
                ? Math.Round((double)keyPasses.Value / appearances.Value, 2) : null,
            DribbleSuccessRate = (dribbleSuccess.HasValue && dribbleAttempts is > 0)
                ? Math.Round((double)dribbleSuccess.Value / dribbleAttempts.Value * 100, 1) : null
        };
    }

    private static PlayerProfileDto MapToProfileDtoFromDb(Player player, PlayerSeasonStatistic? stat)
    {
        return new PlayerProfileDto
        {
            ExternalPlayerId = player.ExternalPlayerId,
            Name = player.Name,
            FirstName = player.FirstName,
            LastName = player.LastName,
            Age = null,
            DateOfBirth = player.DateOfBirth?.ToString("yyyy-MM-dd"),
            Nationality = player.Nationality,
            Position = player.Position,
            PhotoUrl = player.PhotoUrl,
            Height = player.Height,
            Weight = player.Weight,
            ClubName = stat?.Club?.Name,
            ClubLogoUrl = stat?.Club?.LogoUrl,
            League = stat?.League,
            Season = stat?.Season ?? SeasonConfig.DefaultSeason,
            Appearances = stat?.Appearances,
            Goals = stat?.Goals,
            Assists = stat?.Assists,
            MinutesPlayed = stat?.MinutesPlayed,
            YellowCards = stat?.YellowCards,
            RedCards = stat?.RedCards,
            Rating = stat?.Rating,
            ShotsTotalPerGame = stat?.ShotsTotalPerGame,
            KeyPassesPerGame = stat?.KeyPassesPerGame,
            DribbleSuccessRate = stat?.DribbleSuccessRate
        };
    }

    /// <summary>
    /// Returns a priority rank for a league name (lower = higher priority).
    /// Priority tiers:
    ///   1 – Premier League
    ///   2 – La Liga
    ///   3 – Bundesliga
    ///   4 – Serie A
    ///   5 – Ligue 1
    ///   6 – Any other domestic league
    ///   7 – UEFA Champions League / Europa League / cups
    ///   8 – Friendlies / international
    /// </summary>
    private static int GetLeaguePriority(string? leagueName)
    {
        if (string.IsNullOrEmpty(leagueName)) return 6;

        var name = leagueName.Trim();

        if (name.Equals("Premier League", StringComparison.OrdinalIgnoreCase)) return 1;
        if (name.Equals("La Liga", StringComparison.OrdinalIgnoreCase)) return 2;
        if (name.Equals("Bundesliga", StringComparison.OrdinalIgnoreCase)) return 3;
        if (name.Equals("Serie A", StringComparison.OrdinalIgnoreCase)) return 4;
        if (name.Equals("Ligue 1", StringComparison.OrdinalIgnoreCase)) return 5;

        // Tier 7: UEFA / continental cups
        if (name.Contains("Champions League", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Europa League", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("UEFA", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Cup", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Coupe", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Copa", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Coppa", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Pokal", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("FA Cup", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("EFL Cup", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Carabao", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Super Cup", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Supercup", StringComparison.OrdinalIgnoreCase))
            return 7;

        // Tier 8: Friendlies / international
        if (name.Contains("Friendly", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Friendlies", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("International", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("World Cup", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Nations League", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Euro", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Olympics", StringComparison.OrdinalIgnoreCase))
            return 8;

        // Tier 6: other domestic leagues
        return 6;
    }

    private static DateOnly? ParseDateOnly(string? dateStr)
    {
        if (string.IsNullOrEmpty(dateStr)) return null;
        if (DateOnly.TryParseExact(dateStr, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var d))
            return d;
        return null;
    }
}
