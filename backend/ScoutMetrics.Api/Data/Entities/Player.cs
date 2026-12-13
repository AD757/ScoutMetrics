namespace ScoutMetrics.Api.Data.Entities;

public class Player
{
    public int Id { get; set; }
    public int ExternalPlayerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Nationality { get; set; } = string.Empty;
    public DateOnly? DateOfBirth { get; set; }
    public string Position { get; set; } = string.Empty;
    public string PhotoUrl { get; set; } = string.Empty;
    public string Height { get; set; } = string.Empty;
    public string Weight { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
