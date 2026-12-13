using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScoutMetrics.Api.Data;
using ScoutMetrics.Api.Data.Entities;

namespace ScoutMetrics.Api.Controllers;

/// <summary>
/// One-time data seed endpoint. Protected by a secret token.
/// Call POST /api/seed?token=YOUR_SEED_TOKEN once to populate the database.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SeedController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public SeedController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    [HttpPost]
    public async Task<IActionResult> Seed([FromQuery] string token, CancellationToken ct)
    {
        var expectedToken = _config["Seed__Token"];
        if (string.IsNullOrEmpty(expectedToken) || token != expectedToken)
            return Unauthorized(new { error = "Invalid or missing seed token." });

        if (await _db.Players.AnyAsync(ct))
            return Ok(new { message = "Database already seeded.", players = await _db.Players.CountAsync(ct) });

        var now = DateTime.UtcNow;

        // --- Clubs ---
        var clubs = new Dictionary<string, Club>
        {
            ["mancity"]  = new Club { ExternalClubId = 50,  Name = "Manchester City",    LogoUrl = "https://media.api-sports.io/football/teams/50.png" },
            ["liverpool"]= new Club { ExternalClubId = 40,  Name = "Liverpool",          LogoUrl = "https://media.api-sports.io/football/teams/40.png" },
            ["arsenal"]  = new Club { ExternalClubId = 42,  Name = "Arsenal",            LogoUrl = "https://media.api-sports.io/football/teams/42.png" },
            ["realmadrid"]= new Club { ExternalClubId = 541, Name = "Real Madrid",       LogoUrl = "https://media.api-sports.io/football/teams/541.png" },
            ["barcelona"]= new Club { ExternalClubId = 529, Name = "Barcelona",          LogoUrl = "https://media.api-sports.io/football/teams/529.png" },
            ["bayern"]   = new Club { ExternalClubId = 157, Name = "Bayern München",     LogoUrl = "https://media.api-sports.io/football/teams/157.png" },
            ["leverkusen"]= new Club { ExternalClubId = 168, Name = "Bayer Leverkusen",  LogoUrl = "https://media.api-sports.io/football/teams/168.png" },
            ["inter"]    = new Club { ExternalClubId = 505, Name = "Inter",              LogoUrl = "https://media.api-sports.io/football/teams/505.png" },
            ["acmilan"]  = new Club { ExternalClubId = 489, Name = "AC Milan",           LogoUrl = "https://media.api-sports.io/football/teams/489.png" },
            ["juventus"] = new Club { ExternalClubId = 496, Name = "Juventus",           LogoUrl = "https://media.api-sports.io/football/teams/496.png" },
            ["psg"]      = new Club { ExternalClubId = 85,  Name = "Paris Saint Germain",LogoUrl = "https://media.api-sports.io/football/teams/85.png" },
        };
        _db.Clubs.AddRange(clubs.Values);
        await _db.SaveChangesAsync(ct);

        // --- Players + Stats ---
        var seed = new (int ExtId, string Name, string First, string Last, string Nat, string Pos, string Club, string League, int Apps, int Goals, int Assists, int Mins, int Yel, int Red)[]
        {
            // Premier League
            (1100, "E. Haaland",    "Erling",    "Haaland",    "Norway",      "Attacker",   "mancity",   "Premier League", 32, 27, 7,  2605, 1, 0),
            (306,  "Mohamed Salah", "Mohamed",   "Salah",      "Egypt",       "Attacker",   "liverpool", "Premier League", 32, 18, 9,  2634, 1, 0),
            (1460, "B. Saka",       "Bukayo",    "Saka",       "England",     "Attacker",   "arsenal",   "Premier League", 35, 16, 9,  2947, 5, 0),
            (631,  "P. Foden",      "Phil",      "Foden",      "England",     "Midfielder", "mancity",   "Premier League", 35, 19, 8,  2831, 3, 0),
            (629,  "K. De Bruyne",  "Kevin",     "De Bruyne",  "Belgium",     "Midfielder", "mancity",   "Premier League", 23, 4,  7,  1694, 2, 0),
            // La Liga
            (278,  "Kylian Mbappé", "Kylian",    "Mbappé",     "France",      "Attacker",   "realmadrid","La Liga",        29, 27, 7,  2345, 3, 0),
            (129718,"J. Bellingham","Jude",      "Bellingham", "England",     "Midfielder", "realmadrid","La Liga",        35, 19, 11, 2902, 6, 0),
            (762,  "Vinícius Júnior","Vinícius", "Júnior",     "Brazil",      "Attacker",   "realmadrid","La Liga",        29, 15, 9,  2278, 7, 0),
            (133609,"Pedri",        "Pedro",     "González",   "Spain",       "Midfielder", "barcelona", "La Liga",        24, 8,  5,  1859, 4, 0),
            // Bundesliga
            (184,  "H. Kane",       "Harry",     "Kane",       "England",     "Attacker",   "bayern",    "Bundesliga",     32, 36, 8,  2714, 4, 0),
            (181812,"J. Musiala",   "Jamal",     "Musiala",    "Germany",     "Midfielder", "bayern",    "Bundesliga",     32, 12, 8,  2612, 3, 0),
            (203224,"F. Wirtz",     "Florian",   "Wirtz",      "Germany",     "Midfielder", "leverkusen","Bundesliga",     32, 11, 11, 2556, 4, 0),
            // Serie A
            (217,  "L. Martinez",   "Lautaro",   "Martínez",   "Argentina",   "Attacker",   "inter",     "Serie A",        33, 24, 11, 2721, 5, 0),
            (21509,"M. Thuram",     "Marcus",    "Thuram",     "France",      "Attacker",   "inter",     "Serie A",        34, 13, 7,  2817, 5, 0),
            (30558,"N. Barella",    "Nicolò",    "Barella",    "Italy",       "Midfielder", "inter",     "Serie A",        35, 6,  11, 2947, 9, 0),
            (22236,"R. Leao",       "Rafael",    "Leão",       "Portugal",    "Attacker",   "acmilan",   "Serie A",        34, 10, 10, 2673, 3, 0),
            (17,   "C. Pulisic",    "Christian", "Pulisic",    "USA",         "Midfielder", "acmilan",   "Serie A",        37, 15, 11, 2976, 2, 0),
            (36902,"T. Reijnders",  "Tijjani",   "Reijnders",  "Netherlands", "Midfielder", "acmilan",   "Serie A",        36, 10, 4,  2905, 5, 0),
            (30415,"D. Vlahovic",   "Dušan",     "Vlahović",   "Serbia",      "Attacker",   "juventus",  "Serie A",        34, 16, 1,  2638, 7, 1),
            (339883,"K. Yildiz",    "Kenan",     "Yıldız",     "Turkey",      "Attacker",   "juventus",  "Serie A",        36, 11, 6,  2545, 3, 0),
            // Ligue 1
            (161904,"B. Barcola",   "Bradley",   "Barcola",    "France",      "Attacker",   "psg",       "Ligue 1",        36, 15, 9,  2622, 3, 0),
            (41585,"G. Ramos",      "Gonçalo",   "Ramos",      "Portugal",    "Attacker",   "psg",       "Ligue 1",        35, 16, 5,  2588, 4, 0),
            (9,    "A. Hakimi",     "Achraf",    "Hakimi",     "Morocco",     "Defender",   "psg",       "Ligue 1",        34, 4,  9,  2884, 7, 0),
            (153,  "O. Dembélé",    "Ousmane",   "Dembélé",    "France",      "Attacker",   "psg",       "Ligue 1",        36, 20, 11, 2914, 4, 0),
        };

        foreach (var s in seed)
        {
            var player = new Player
            {
                ExternalPlayerId = s.ExtId,
                Name = s.Name,
                FirstName = s.First,
                LastName = s.Last,
                Nationality = s.Nat,
                Position = s.Pos,
                PhotoUrl = $"https://media.api-sports.io/football/players/{s.ExtId}.png",
                Height = "",
                Weight = "",
                UpdatedAt = now
            };
            _db.Players.Add(player);
            await _db.SaveChangesAsync(ct);

            var club = clubs[s.Club];
            var stat = new PlayerSeasonStatistic
            {
                PlayerId = player.Id,
                ClubId = club.Id,
                Season = 2023,
                League = s.League,
                Appearances = s.Apps,
                Goals = s.Goals,
                Assists = s.Assists,
                MinutesPlayed = s.Mins,
                YellowCards = s.Yel,
                RedCards = s.Red,
                UpdatedAt = now
            };
            _db.PlayerSeasonStatistics.Add(stat);
            await _db.SaveChangesAsync(ct);
        }

        return Ok(new { message = "Seeded successfully.", players = seed.Length });
    }
}
