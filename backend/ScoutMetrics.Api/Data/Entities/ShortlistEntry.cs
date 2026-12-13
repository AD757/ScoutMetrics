namespace ScoutMetrics.Api.Data.Entities;

public class ShortlistEntry
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public string? Note { get; set; }
    public DateTime AddedAt { get; set; }

    public Player Player { get; set; } = null!;
}
