namespace ScoutMetrics.Api.Services.Players.Dtos;

public class PlayerProfileDto : PlayerSearchResultDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public int? Age { get; set; }
    public string? DateOfBirth { get; set; }
    public string? Height { get; set; }
    public string? Weight { get; set; }
    public string? League { get; set; }
    public int? Appearances { get; set; }
    public int? Goals { get; set; }
    public int? Assists { get; set; }
    public int? MinutesPlayed { get; set; }
    public int? YellowCards { get; set; }
    public int? RedCards { get; set; }
    public string? Rating { get; set; }
    public double? ShotsTotalPerGame { get; set; }
    public double? KeyPassesPerGame { get; set; }
    public double? DribbleSuccessRate { get; set; }
}
