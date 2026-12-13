namespace ScoutMetrics.Api.Services.Shortlist.Dtos;

public record ShortlistEntryDto(int Id, int ExternalPlayerId, string Name, string? Position, string? PhotoUrl, string? ClubName, string? Nationality, string? Note, DateTime AddedAt);
