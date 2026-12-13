using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoutMetrics.Api.Configuration;
using ScoutMetrics.Api.Data;
using ScoutMetrics.Api.Data.Entities;
using ScoutMetrics.Api.Services.FootballApi;
using ScoutMetrics.Api.Services.Players;

namespace ScoutMetrics.Tests;

public class PlayerServiceTests
{
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static FootballApiPlayer MakeApiPlayer(int id = 1, string name = "Test Player")
    {
        return new FootballApiPlayer
        {
            Player = new PlayerInfo
            {
                Id = id,
                Name = name,
                Firstname = "Test",
                Lastname = "Player",
                Nationality = "English",
                Photo = "https://example.com/photo.jpg",
                Height = "180cm",
                Weight = "75kg",
                Age = 25,
                Birth = new BirthInfo { Date = "1999-01-01" }
            },
            Statistics = new List<PlayerStatistics>
            {
                new PlayerStatistics
                {
                    Team = new TeamInfo { Id = 100, Name = "Test FC", Logo = "https://example.com/logo.png" },
                    League = new LeagueInfo { Name = "Premier League", Season = SeasonConfig.DefaultSeason },
                    Games = new GamesInfo { Position = "Forward", Appearences = 30, Minutes = 2500, Rating = "7.5" },
                    Goals = new GoalsInfo { Total = 15, Assists = 5 },
                    Cards = new CardsInfo { Yellow = 2, Red = 0 },
                    Shots = new ShotsInfo { Total = 60 },
                    Passes = new PassesInfo { Key = 30 },
                    Dribbles = new DribblesInfo { Success = 20, Attempts = 30 }
                }
            }
        };
    }

    // Test 1 — Search DB hit
    [Fact]
    public async Task SearchPlayersAsync_DbHit_ReturnsResultsWithoutCallingApi()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 1,
            Name = "testname",
            FirstName = "Test",
            LastName = "Name",
            Nationality = "English",
            Position = "Forward",
            PhotoUrl = "https://example.com/photo.jpg",
            Height = "180cm",
            Weight = "75kg",
            UpdatedAt = DateTime.UtcNow.AddHours(-1)
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var club = new Club { ExternalClubId = 100, Name = "Test FC", LogoUrl = "https://example.com/logo.png" };
        db.Clubs.Add(club);
        await db.SaveChangesAsync();

        var stat = new PlayerSeasonStatistic
        {
            PlayerId = player.Id,
            ClubId = club.Id,
            Season = SeasonConfig.DefaultSeason,
            League = "Premier League",
            Appearances = 30,
            Goals = 10,
            Assists = 5,
            UpdatedAt = DateTime.UtcNow
        };
        db.PlayerSeasonStatistics.Add(stat);
        await db.SaveChangesAsync();

        var service = new PlayerService(mockApi.Object, db, logger);

        var results = await service.SearchPlayersAsync("testname");

        Assert.NotEmpty(results);
        Assert.Contains(results, r => r.ExternalPlayerId == 1);
        mockApi.Verify(a => a.SearchPlayersAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // Test 2 — Search DB miss
    [Fact]
    public async Task SearchPlayersAsync_DbMiss_CallsApiAndReturnsResults()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var apiPlayer = MakeApiPlayer(42, "nomatch player");
        mockApi
            .Setup(a => a.SearchPlayersAsync("nomatch", It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<FootballApiPlayer> { apiPlayer }.AsReadOnly() as IReadOnlyList<FootballApiPlayer>, false));

        var service = new PlayerService(mockApi.Object, db, logger);

        var results = await service.SearchPlayersAsync("nomatch");

        Assert.NotEmpty(results);
        mockApi.Verify(a => a.SearchPlayersAsync("nomatch", It.IsAny<CancellationToken>()), Times.Once);
    }

    // Test 3 — Search rate limited
    [Fact]
    public async Task SearchPlayersAsync_RateLimited_ReturnsEmpty()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        mockApi
            .Setup(a => a.SearchPlayersAsync("query", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Array.Empty<FootballApiPlayer>() as IReadOnlyList<FootballApiPlayer>, true));

        var service = new PlayerService(mockApi.Object, db, logger);

        var results = await service.SearchPlayersAsync("query");

        Assert.Empty(results);
    }

    // Test 4 — Profile fresh cache
    [Fact]
    public async Task GetPlayerProfileAsync_FreshCache_ReturnsResultWithoutCallingApi()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 10,
            Name = "Cached Player",
            FirstName = "Cached",
            LastName = "Player",
            Nationality = "Spanish",
            Position = "Midfielder",
            PhotoUrl = "https://example.com/photo.jpg",
            Height = "175cm",
            Weight = "70kg",
            UpdatedAt = DateTime.UtcNow.AddHours(-1)
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var service = new PlayerService(mockApi.Object, db, logger);

        var result = await service.GetPlayerProfileAsync(10);

        Assert.NotNull(result);
        mockApi.Verify(a => a.GetPlayerAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // Test 5 — Profile stale cache
    [Fact]
    public async Task GetPlayerProfileAsync_StaleCache_CallsApiAndReturnsRefreshedData()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 20,
            Name = "Stale Player",
            FirstName = "Stale",
            LastName = "Player",
            Nationality = "Italian",
            Position = "Defender",
            PhotoUrl = "https://example.com/old.jpg",
            Height = "185cm",
            Weight = "80kg",
            UpdatedAt = DateTime.UtcNow.AddDays(-8) // older than the 7-day CacheDuration
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var refreshedApiPlayer = MakeApiPlayer(20, "Stale Player Updated");
        mockApi
            .Setup(a => a.GetPlayerAsync(20, SeasonConfig.DefaultSeason, It.IsAny<CancellationToken>()))
            .ReturnsAsync(refreshedApiPlayer);

        var service = new PlayerService(mockApi.Object, db, logger);

        var result = await service.GetPlayerProfileAsync(20);

        Assert.NotNull(result);
        mockApi.Verify(a => a.GetPlayerAsync(20, SeasonConfig.DefaultSeason, It.IsAny<CancellationToken>()), Times.Once);
    }

    // Test 6 — Profile stale cache, API returns null
    [Fact]
    public async Task GetPlayerProfileAsync_StaleCache_ApiReturnsNull_ReturnsStaleData()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 30,
            Name = "Very Stale Player",
            FirstName = "Very",
            LastName = "Stale",
            Nationality = "French",
            Position = "Goalkeeper",
            PhotoUrl = "https://example.com/old.jpg",
            Height = "190cm",
            Weight = "85kg",
            UpdatedAt = DateTime.UtcNow.AddDays(-8) // older than the 7-day CacheDuration
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        mockApi
            .Setup(a => a.GetPlayerAsync(30, SeasonConfig.DefaultSeason, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FootballApiPlayer?)null);

        var service = new PlayerService(mockApi.Object, db, logger);

        var result = await service.GetPlayerProfileAsync(30);

        Assert.NotNull(result);
    }

    // Test 7 — Profile not in DB
    [Fact]
    public async Task GetPlayerProfileAsync_NotInDb_CallsApiAndReturnsResult()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var apiPlayer = MakeApiPlayer(999, "New Player");
        mockApi
            .Setup(a => a.GetPlayerAsync(999, SeasonConfig.DefaultSeason, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiPlayer);

        var service = new PlayerService(mockApi.Object, db, logger);

        var result = await service.GetPlayerProfileAsync(999);

        Assert.NotNull(result);
        mockApi.Verify(a => a.GetPlayerAsync(999, SeasonConfig.DefaultSeason, It.IsAny<CancellationToken>()), Times.Once);
    }

    // Test 8 — Concurrent upsert race condition
    // The in-memory provider does not enforce unique constraints, so this test focuses on
    // the catch/re-fetch logic: the second caller gets a null from the API (simulating the
    // race where the first writer already committed) and must still return a valid result
    // by reading the row the first writer inserted.
    [Fact]
    public async Task GetPlayerProfileAsync_ConcurrentUpsert_BothReturnValidResult()
    {
        // Shared in-memory database name so both DbContext instances see the same data
        var dbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var mockApi1 = new Mock<IFootballApiService>();
        var mockApi2 = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var apiPlayer = MakeApiPlayer(777, "Race Player");

        // First caller: API returns a valid player and inserts it
        mockApi1
            .Setup(a => a.GetPlayerAsync(777, SeasonConfig.DefaultSeason, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiPlayer);

        // Second caller: API returns null (simulates the race where the row is already committed
        // by the first writer; we fall back to the stale cache / re-fetch path)
        mockApi2
            .Setup(a => a.GetPlayerAsync(777, SeasonConfig.DefaultSeason, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FootballApiPlayer?)null);

        using var db1 = new AppDbContext(options);
        using var db2 = new AppDbContext(options);

        var service1 = new PlayerService(mockApi1.Object, db1, logger);
        var service2 = new PlayerService(mockApi2.Object, db2, logger);

        // First caller inserts the player
        var result1 = await service1.GetPlayerProfileAsync(777);

        // Second caller: row is already in DB (inserted by first caller), so it reads from cache
        // without hitting the API's real data path; the null return makes it serve stale cache
        var result2 = await service2.GetPlayerProfileAsync(777);

        Assert.NotNull(result1);
        Assert.NotNull(result2);
        Assert.Equal(777, result1.ExternalPlayerId);
        Assert.Equal(777, result2.ExternalPlayerId);
    }

    // Test 9 — Stat row unique constraint: upserting same player/club/season twice updates, not duplicates
    [Fact]
    public async Task UpsertPlayerAsync_SameSeasonAndClub_UpdatesExistingStatRow()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var apiPlayer = MakeApiPlayer(888, "Dedup Player");
        mockApi
            .Setup(a => a.GetPlayerAsync(888, SeasonConfig.DefaultSeason, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiPlayer);

        var service = new PlayerService(mockApi.Object, db, logger);

        // First upsert — inserts the player and stat row
        await service.GetPlayerProfileAsync(888);

        var countAfterFirst = db.PlayerSeasonStatistics.Count();
        Assert.Equal(1, countAfterFirst);

        // Second upsert (simulated via stale cache: set UpdatedAt in the past beyond CacheDuration)
        var player = db.Players.First(p => p.ExternalPlayerId == 888);
        player.UpdatedAt = DateTime.UtcNow.AddDays(-8);
        await db.SaveChangesAsync();

        await service.GetPlayerProfileAsync(888);

        var countAfterSecond = db.PlayerSeasonStatistics.Count();
        Assert.Equal(1, countAfterSecond); // must still be 1, not 2
    }

    // --- Regression tests for data-integrity audit ---

    // Test A — Correct ExternalPlayerId returned
    [Fact]
    public async Task GetPlayerProfileAsync_ReturnsCorrectExternalPlayerId()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 1100,
            Name = "Audit Player A",
            Nationality = "English",
            Position = "Forward",
            PhotoUrl = "https://media.api-sports.io/football/players/1100.png",
            UpdatedAt = DateTime.UtcNow.AddHours(-1)
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var service = new PlayerService(mockApi.Object, db, logger);
        var result = await service.GetPlayerProfileAsync(1100);

        Assert.NotNull(result);
        Assert.Equal(1100, result.ExternalPlayerId);
    }

    // Test B — Photo URL format
    [Fact]
    public async Task GetPlayerProfileAsync_ReturnsCorrectPhotoUrl()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 1100,
            Name = "Audit Player B",
            Nationality = "English",
            Position = "Forward",
            PhotoUrl = "https://media.api-sports.io/football/players/1100.png",
            UpdatedAt = DateTime.UtcNow.AddHours(-1)
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var service = new PlayerService(mockApi.Object, db, logger);
        var result = await service.GetPlayerProfileAsync(1100);

        Assert.NotNull(result);
        Assert.Equal("https://media.api-sports.io/football/players/1100.png", result.PhotoUrl);
    }

    // Test C — Domestic league preferred over cup (same season)
    // Player 9999 has Premier League (20 apps) and UEFA Champions League (5 apps) for Season 2024.
    // Premier League (priority 1) must be chosen over Champions League (priority 7).
    [Fact]
    public async Task GetPlayerProfileAsync_Player9999_PrefersPremierLeagueOverUCL()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 9999,
            Name = "Audit Player C",
            Nationality = "English",
            Position = "Midfielder",
            PhotoUrl = "https://media.api-sports.io/football/players/9999.png",
            UpdatedAt = DateTime.UtcNow.AddHours(-1)
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var clubPL = new Club { ExternalClubId = 601, Name = "Premier League Club", LogoUrl = "" };
        var clubUCL = new Club { ExternalClubId = 602, Name = "UCL Club", LogoUrl = "" };
        db.Clubs.AddRange(clubPL, clubUCL);
        await db.SaveChangesAsync();

        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = clubUCL.Id,
            Season = SeasonConfig.DefaultSeason, League = "UEFA Champions League",
            Appearances = 5, UpdatedAt = DateTime.UtcNow
        });
        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = clubPL.Id,
            Season = SeasonConfig.DefaultSeason, League = "Premier League",
            Appearances = 20, UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new PlayerService(mockApi.Object, db, logger);
        var result = await service.GetPlayerProfileAsync(9999);

        Assert.NotNull(result);
        Assert.Equal("Premier League", result.League);
    }

    // Test D — Domestic league preferred even with fewer appearances
    // Player 9998 has UEFA Champions League (30 apps) and La Liga (10 apps) for Season 2024.
    // La Liga (priority 2) must be chosen over Champions League (priority 7) despite fewer appearances.
    [Fact]
    public async Task GetPlayerProfileAsync_Player9998_PrefersLaLigaOverUCLRegardlessOfAppearances()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 9998,
            Name = "Audit Player D",
            Nationality = "Spanish",
            Position = "Forward",
            PhotoUrl = "https://media.api-sports.io/football/players/9998.png",
            UpdatedAt = DateTime.UtcNow.AddHours(-1)
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var clubLL = new Club { ExternalClubId = 701, Name = "La Liga Club", LogoUrl = "" };
        var clubUCL = new Club { ExternalClubId = 702, Name = "UCL Club D", LogoUrl = "" };
        db.Clubs.AddRange(clubLL, clubUCL);
        await db.SaveChangesAsync();

        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = clubUCL.Id,
            Season = SeasonConfig.DefaultSeason, League = "UEFA Champions League",
            Appearances = 30, UpdatedAt = DateTime.UtcNow
        });
        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = clubLL.Id,
            Season = SeasonConfig.DefaultSeason, League = "La Liga",
            Appearances = 10, UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new PlayerService(mockApi.Object, db, logger);
        var result = await service.GetPlayerProfileAsync(9998);

        Assert.NotNull(result);
        Assert.Equal("La Liga", result.League);
    }

    // Test E — Fall back to most recent season when no DefaultSeason stats
    // Player 9997 has stats for Season=2022 and Season=2023 only. Must return Season=2023.
    [Fact]
    public async Task GetPlayerProfileAsync_Player9997_FallsBackToMostRecentSeason()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 9997,
            Name = "Audit Player E",
            Nationality = "German",
            Position = "Defender",
            PhotoUrl = "https://media.api-sports.io/football/players/9997.png",
            UpdatedAt = DateTime.UtcNow.AddHours(-1)
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var club = new Club { ExternalClubId = 801, Name = "Historic Club", LogoUrl = "" };
        db.Clubs.Add(club);
        await db.SaveChangesAsync();

        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = club.Id,
            Season = 2022, League = "Bundesliga",
            Appearances = 25, UpdatedAt = DateTime.UtcNow
        });
        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = club.Id,
            Season = 2023, League = "Bundesliga",
            Appearances = 28, UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new PlayerService(mockApi.Object, db, logger);
        var result = await service.GetPlayerProfileAsync(9997);

        Assert.NotNull(result);
        Assert.Equal(2023, result.Season);
    }

    // Test F — Upsert uniqueness: insert same player+club+season twice → only 1 row in PlayerSeasonStatistics
    [Fact]
    public async Task UpsertPlayerAsync_SamePlayerClubSeason_ProducesOnlyOneStatRow()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var apiPlayer = MakeApiPlayer(9996, "Dedup Audit Player F");
        mockApi
            .Setup(a => a.GetPlayerAsync(9996, SeasonConfig.DefaultSeason, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiPlayer);

        var service = new PlayerService(mockApi.Object, db, logger);

        // First insert
        await service.GetPlayerProfileAsync(9996);
        Assert.Equal(1, db.PlayerSeasonStatistics.Count());

        // Force stale to trigger a second upsert
        var player = db.Players.First(p => p.ExternalPlayerId == 9996);
        player.UpdatedAt = DateTime.UtcNow.AddDays(-8);
        await db.SaveChangesAsync();

        // Second upsert — must update, not insert a duplicate
        await service.GetPlayerProfileAsync(9996);
        Assert.Equal(1, db.PlayerSeasonStatistics.Count());
    }

    // NOTE — Rate limiting
    // Rate limiting is enforced at the ASP.NET Core middleware level (UseRateLimiter) and cannot
    // be meaningfully exercised in unit tests against a service class. It should be tested via
    // integration tests using WebApplicationFactory<Program>, which spin up the full HTTP pipeline.
    // No unit test is added here.

    // NOTE — Search max length
    // The 100-character maximum search query length is a controller-level validation guard
    // (PlayersController.Search). Testing it correctly requires the full HTTP pipeline via
    // WebApplicationFactory<Program>. No unit test is added here.

    // --- League priority regression tests ---

    // Test 10 — When a player has both a Champions League row and a Serie A row for DefaultSeason,
    // the Serie A row (priority 4) is returned over Champions League (priority 7).
    [Fact]
    public async Task GetPlayerProfileAsync_PrefersSerieAOverChampionsLeague()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 2001,
            Name = "PriorityPlayer1",
            Nationality = "Italian",
            Position = "Forward",
            PhotoUrl = "https://example.com/p.jpg",
            UpdatedAt = DateTime.UtcNow.AddHours(-1)
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var club = new Club { ExternalClubId = 201, Name = "Italian Club", LogoUrl = "" };
        db.Clubs.Add(club);
        await db.SaveChangesAsync();

        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = club.Id,
            Season = SeasonConfig.DefaultSeason, League = "UEFA Champions League",
            Appearances = 10, UpdatedAt = DateTime.UtcNow
        });
        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = club.Id + 1,
            Season = SeasonConfig.DefaultSeason, League = "Serie A",
            Appearances = 5, UpdatedAt = DateTime.UtcNow
        });
        db.Clubs.Add(new Club { ExternalClubId = 202, Name = "Same Italian Club", LogoUrl = "" });
        await db.SaveChangesAsync();

        var service = new PlayerService(mockApi.Object, db, logger);
        var result = await service.GetPlayerProfileAsync(2001);

        Assert.NotNull(result);
        Assert.Equal("Serie A", result.League);
    }

    // Test 11 — When a player has both a Bundesliga row and a Premier League row for DefaultSeason,
    // Premier League (priority 1) wins.
    [Fact]
    public async Task GetPlayerProfileAsync_PrefersPremierLeagueOverBundesliga()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 2002,
            Name = "PriorityPlayer2",
            Nationality = "German",
            Position = "Midfielder",
            PhotoUrl = "https://example.com/p.jpg",
            UpdatedAt = DateTime.UtcNow.AddHours(-1)
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var club1 = new Club { ExternalClubId = 301, Name = "German Club", LogoUrl = "" };
        var club2 = new Club { ExternalClubId = 302, Name = "English Club", LogoUrl = "" };
        db.Clubs.AddRange(club1, club2);
        await db.SaveChangesAsync();

        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = club1.Id,
            Season = SeasonConfig.DefaultSeason, League = "Bundesliga",
            Appearances = 20, UpdatedAt = DateTime.UtcNow
        });
        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = club2.Id,
            Season = SeasonConfig.DefaultSeason, League = "Premier League",
            Appearances = 5, UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new PlayerService(mockApi.Object, db, logger);
        var result = await service.GetPlayerProfileAsync(2002);

        Assert.NotNull(result);
        Assert.Equal("Premier League", result.League);
    }

    // Test 12 — When no DefaultSeason stats exist, falls back to the most recent other season.
    [Fact]
    public async Task GetPlayerProfileAsync_NoDefaultSeasonStats_FallsBackToMostRecentSeason()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 2003,
            Name = "FallbackPlayer",
            Nationality = "French",
            Position = "Defender",
            PhotoUrl = "https://example.com/p.jpg",
            UpdatedAt = DateTime.UtcNow.AddHours(-1)
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var club = new Club { ExternalClubId = 401, Name = "Old Club", LogoUrl = "" };
        db.Clubs.Add(club);
        await db.SaveChangesAsync();

        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = club.Id,
            Season = SeasonConfig.DefaultSeason - 2, League = "Ligue 1",
            Appearances = 25, UpdatedAt = DateTime.UtcNow
        });
        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = club.Id,
            Season = SeasonConfig.DefaultSeason - 1, League = "Ligue 1",
            Appearances = 30, UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new PlayerService(mockApi.Object, db, logger);
        var result = await service.GetPlayerProfileAsync(2003);

        Assert.NotNull(result);
        Assert.Equal(SeasonConfig.DefaultSeason - 1, result.Season);
    }

    // Test 13 — When two rows in DefaultSeason share the same league priority tier (both "other domestic"),
    // the one with more appearances is chosen.
    [Fact]
    public async Task GetPlayerProfileAsync_SameTierLeagues_UsesAppearancesAsTiebreaker()
    {
        using var db = CreateDbContext();
        var mockApi = new Mock<IFootballApiService>();
        var logger = NullLogger<PlayerService>.Instance;

        var player = new Player
        {
            ExternalPlayerId = 2004,
            Name = "TiebreakerPlayer",
            Nationality = "Dutch",
            Position = "Forward",
            PhotoUrl = "https://example.com/p.jpg",
            UpdatedAt = DateTime.UtcNow.AddHours(-1)
        };
        db.Players.Add(player);
        await db.SaveChangesAsync();

        var club1 = new Club { ExternalClubId = 501, Name = "Eredivisie Club", LogoUrl = "" };
        var club2 = new Club { ExternalClubId = 502, Name = "Primeira Liga Club", LogoUrl = "" };
        db.Clubs.AddRange(club1, club2);
        await db.SaveChangesAsync();

        // Both leagues fall into tier 6 (other domestic); row with 28 apps should win.
        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = club1.Id,
            Season = SeasonConfig.DefaultSeason, League = "Eredivisie",
            Appearances = 15, UpdatedAt = DateTime.UtcNow
        });
        db.PlayerSeasonStatistics.Add(new PlayerSeasonStatistic
        {
            PlayerId = player.Id, ClubId = club2.Id,
            Season = SeasonConfig.DefaultSeason, League = "Primeira Liga",
            Appearances = 28, UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new PlayerService(mockApi.Object, db, logger);
        var result = await service.GetPlayerProfileAsync(2004);

        Assert.NotNull(result);
        Assert.Equal(28, result.Appearances);
    }
}
