namespace ScoutMetrics.Api.Data.Entities;

public class PlayerSeasonStatistic
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public int ClubId { get; set; }
    public int Season { get; set; }
    public string League { get; set; } = string.Empty;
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
    public DateTime UpdatedAt { get; set; }

    public Player Player { get; set; } = null!;
    public Club Club { get; set; } = null!;
}
