namespace ScoutMetrics.Api.Data.Entities;

public class Club
{
    public int Id { get; set; }
    public int ExternalClubId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string LogoUrl { get; set; } = string.Empty;
}
