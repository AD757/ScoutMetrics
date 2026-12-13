namespace ScoutMetrics.Api.Services.Players.Dtos;

public class PlayerSearchResultDto
{
    public int ExternalPlayerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Nationality { get; set; }
    public string? Position { get; set; }
    public string? PhotoUrl { get; set; }
    public string? ClubName { get; set; }
    public string? ClubLogoUrl { get; set; }
    public int Season { get; set; }
}
