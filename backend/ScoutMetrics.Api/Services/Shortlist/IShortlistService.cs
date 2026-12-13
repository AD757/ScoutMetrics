using ScoutMetrics.Api.Services.Shortlist.Dtos;

namespace ScoutMetrics.Api.Services.Shortlist;

public interface IShortlistService
{
    Task<ShortlistEntryDto[]> GetShortlistAsync(CancellationToken ct = default);
    Task<(ShortlistEntryDto entry, bool conflict)?> AddToShortlistAsync(AddToShortlistRequest request, CancellationToken ct = default);
    Task<bool> RemoveFromShortlistAsync(int id, CancellationToken ct = default);
    Task<bool> UpdateNoteAsync(int id, string? note, CancellationToken ct = default);
}
