namespace ScoutMetrics.Api.Configuration;

public static class SeasonConfig
{
    // API-Football free tier serves completed season data.
    // Season 2023 = the 2023/24 season (Aug 2023 – May 2024), which is the most recent
    // complete season available on the free plan. Season 2024 (2024/25) returns only
    // international/cup data on this tier.
    public const int DefaultSeason = 2023;
}
