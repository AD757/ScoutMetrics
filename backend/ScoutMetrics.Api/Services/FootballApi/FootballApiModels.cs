using System.Text.Json;
using System.Text.Json.Serialization;

namespace ScoutMetrics.Api.Services.FootballApi;

public record FootballApiResponse<T>
{
    [JsonPropertyName("errors")]
    public JsonElement Errors { get; init; }

    [JsonPropertyName("results")]
    public int Results { get; init; }

    [JsonPropertyName("paging")]
    public PagingInfo? Paging { get; init; }

    [JsonPropertyName("response")]
    public List<T> Response { get; init; } = new();
}

public record PagingInfo
{
    [JsonPropertyName("current")]
    public int Current { get; init; }

    [JsonPropertyName("total")]
    public int Total { get; init; }
}

public record FootballApiPlayer
{
    [JsonPropertyName("player")]
    public PlayerInfo Player { get; init; } = null!;

    [JsonPropertyName("statistics")]
    public List<PlayerStatistics> Statistics { get; init; } = new();
}

public record PlayerInfo
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("firstname")]
    public string? Firstname { get; init; }

    [JsonPropertyName("lastname")]
    public string? Lastname { get; init; }

    [JsonPropertyName("age")]
    public int? Age { get; init; }

    [JsonPropertyName("birth")]
    public BirthInfo? Birth { get; init; }

    [JsonPropertyName("nationality")]
    public string? Nationality { get; init; }

    [JsonPropertyName("height")]
    public string? Height { get; init; }

    [JsonPropertyName("weight")]
    public string? Weight { get; init; }

    [JsonPropertyName("injured")]
    public bool? Injured { get; init; }

    [JsonPropertyName("photo")]
    public string? Photo { get; init; }
}

public record BirthInfo
{
    [JsonPropertyName("date")]
    public string? Date { get; init; }

    [JsonPropertyName("place")]
    public string? Place { get; init; }

    [JsonPropertyName("country")]
    public string? Country { get; init; }
}

public record PlayerStatistics
{
    [JsonPropertyName("team")]
    public TeamInfo? Team { get; init; }

    [JsonPropertyName("league")]
    public LeagueInfo? League { get; init; }

    [JsonPropertyName("games")]
    public GamesInfo? Games { get; init; }

    [JsonPropertyName("goals")]
    public GoalsInfo? Goals { get; init; }

    [JsonPropertyName("cards")]
    public CardsInfo? Cards { get; init; }

    [JsonPropertyName("shots")]
    public ShotsInfo? Shots { get; init; }

    [JsonPropertyName("passes")]
    public PassesInfo? Passes { get; init; }

    [JsonPropertyName("dribbles")]
    public DribblesInfo? Dribbles { get; init; }
}

public record TeamInfo
{
    [JsonPropertyName("id")]
    public int? Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("logo")]
    public string? Logo { get; init; }
}

public record LeagueInfo
{
    [JsonPropertyName("id")]
    public int? Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("country")]
    public string? Country { get; init; }

    [JsonPropertyName("logo")]
    public string? Logo { get; init; }

    [JsonPropertyName("flag")]
    public string? Flag { get; init; }

    [JsonPropertyName("season")]
    public int? Season { get; init; }
}

public record GamesInfo
{
    [JsonPropertyName("appearences")]
    public int? Appearences { get; init; }

    [JsonPropertyName("lineups")]
    public int? Lineups { get; init; }

    [JsonPropertyName("minutes")]
    public int? Minutes { get; init; }

    [JsonPropertyName("position")]
    public string? Position { get; init; }

    [JsonPropertyName("rating")]
    public string? Rating { get; init; }
}

public record GoalsInfo
{
    [JsonPropertyName("total")]
    public int? Total { get; init; }

    [JsonPropertyName("assists")]
    public int? Assists { get; init; }
}

public record CardsInfo
{
    [JsonPropertyName("yellow")]
    public int? Yellow { get; init; }

    [JsonPropertyName("yellowred")]
    public int? Yellowred { get; init; }

    [JsonPropertyName("red")]
    public int? Red { get; init; }
}

public record ShotsInfo
{
    [JsonPropertyName("total")]
    public int? Total { get; init; }

    [JsonPropertyName("on")]
    public int? On { get; init; }
}

public record PassesInfo
{
    [JsonPropertyName("key")]
    public int? Key { get; init; }
}

public record DribblesInfo
{
    [JsonPropertyName("attempts")]
    public int? Attempts { get; init; }

    [JsonPropertyName("success")]
    public int? Success { get; init; }
}
