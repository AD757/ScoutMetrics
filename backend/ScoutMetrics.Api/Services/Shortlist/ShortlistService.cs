using Microsoft.EntityFrameworkCore;
using Npgsql;
using ScoutMetrics.Api.Data;
using ScoutMetrics.Api.Data.Entities;
using ScoutMetrics.Api.Services.Players;
using ScoutMetrics.Api.Services.Shortlist.Dtos;

namespace ScoutMetrics.Api.Services.Shortlist;

public class ShortlistService : IShortlistService
{
    private readonly AppDbContext _db;
    private readonly IPlayerService _playerService;

    public ShortlistService(AppDbContext db, IPlayerService playerService)
    {
        _db = db;
        _playerService = playerService;
    }

    public async Task<ShortlistEntryDto[]> GetShortlistAsync(CancellationToken ct = default)
    {
        var entries = await _db.ShortlistEntries
            .Include(e => e.Player)
            .ToListAsync(ct);

        if (entries.Count == 0)
            return [];

        var playerIds = entries.Select(e => e.Player.Id).Distinct().ToList();

        // Single query: most recent season statistic per player
        var clubNames = await _db.PlayerSeasonStatistics
            .Include(s => s.Club)
            .Where(s => playerIds.Contains(s.PlayerId))
            .GroupBy(s => s.PlayerId)
            .Select(g => new
            {
                PlayerId = g.Key,
                ClubName = g.OrderByDescending(s => s.Season).First().Club!.Name
            })
            .ToDictionaryAsync(x => x.PlayerId, x => x.ClubName, ct);

        return entries
            .Select(e => MapToDto(e, clubNames.GetValueOrDefault(e.Player.Id)))
            .ToArray();
    }

    public async Task<(ShortlistEntryDto entry, bool conflict)?> AddToShortlistAsync(AddToShortlistRequest request, CancellationToken ct = default)
    {
        var player = await _db.Players
            .FirstOrDefaultAsync(p => p.ExternalPlayerId == request.ExternalPlayerId, ct);

        if (player == null)
        {
            // Populate the DB via IPlayerService (upserts player)
            try
            {
                await _playerService.GetPlayerProfileAsync(request.ExternalPlayerId, ct);
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException pg && pg.SqlState == "23505")
            {
                // Concurrent insert — first writer already committed the row; just re-fetch below
            }
            player = await _db.Players
                .FirstOrDefaultAsync(p => p.ExternalPlayerId == request.ExternalPlayerId, ct);
        }

        if (player == null)
            return null;

        var existing = await _db.ShortlistEntries
            .Include(e => e.Player)
            .FirstOrDefaultAsync(e => e.PlayerId == player.Id, ct);

        if (existing != null)
        {
            var existingClub = await GetMostRecentClubNameAsync(existing.Player.Id, ct);
            return (MapToDto(existing, existingClub), true);
        }

        var newEntry = new ShortlistEntry
        {
            PlayerId = player.Id,
            Note = request.Note,
            AddedAt = DateTime.UtcNow
        };

        _db.ShortlistEntries.Add(newEntry);
        await _db.SaveChangesAsync(ct);

        // Reload with navigation
        newEntry = await _db.ShortlistEntries
            .Include(e => e.Player)
            .FirstAsync(e => e.Id == newEntry.Id, ct);

        var clubName = await GetMostRecentClubNameAsync(newEntry.Player.Id, ct);
        return (MapToDto(newEntry, clubName), false);
    }

    public async Task<bool> RemoveFromShortlistAsync(int id, CancellationToken ct = default)
    {
        var entry = await _db.ShortlistEntries.FindAsync([id], ct);
        if (entry == null)
            return false;

        _db.ShortlistEntries.Remove(entry);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> UpdateNoteAsync(int id, string? note, CancellationToken ct = default)
    {
        var entry = await _db.ShortlistEntries.FindAsync([id], ct);
        if (entry == null)
            return false;

        entry.Note = note;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    private async Task<string?> GetMostRecentClubNameAsync(int playerId, CancellationToken ct)
    {
        var stat = await _db.PlayerSeasonStatistics
            .Include(s => s.Club)
            .Where(s => s.PlayerId == playerId)
            .OrderByDescending(s => s.Season)
            .FirstOrDefaultAsync(ct);

        return stat?.Club?.Name;
    }

    private static ShortlistEntryDto MapToDto(ShortlistEntry entry, string? clubName)
    {
        return new ShortlistEntryDto(
            entry.Id,
            entry.Player.ExternalPlayerId,
            entry.Player.Name,
            entry.Player.Position,
            entry.Player.PhotoUrl,
            clubName,
            entry.Player.Nationality,
            entry.Note,
            entry.AddedAt
        );
    }
}
