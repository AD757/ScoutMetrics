using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ScoutMetrics.Api.Data;
using ScoutMetrics.Api.Services.Comparison;
using ScoutMetrics.Api.Services.FootballApi;
using ScoutMetrics.Api.Services.Players;
using ScoutMetrics.Api.Services.Shortlist;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// CORS — origins read from configuration so they can be overridden per environment
// (e.g. Cors__AllowedOrigins__0=https://your-domain.com)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
if (allowedOrigins == null || allowedOrigins.Length == 0)
{
    // Fall back to localhost:3000 and log a warning at startup
    allowedOrigins = ["http://localhost:3000"];
    // Warning logged after the app is built (see below)
}

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Rate limiting (built into ASP.NET Core — no extra package needed)
var searchRpm = builder.Configuration.GetValue<int?>("RateLimiting:SearchRequestsPerMinute") ?? 20;
var standardRpm = builder.Configuration.GetValue<int?>("RateLimiting:StandardRequestsPerMinute") ?? 60;

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("search", opt =>
    {
        opt.PermitLimit = searchRpm;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("standard", opt =>
    {
        opt.PermitLimit = standardRpm;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { error = "Too many requests. Please try again later." }, ct);
    };
});

// OpenAPI / Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

// Controllers
builder.Services.AddControllers();

// API-Football HTTP client
builder.Services.AddHttpClient<FootballApiService>(client =>
{
    client.BaseAddress = new Uri("https://v3.football.api-sports.io/");
    var apiKey = builder.Configuration["ApiFootball:ApiKey"] ?? builder.Configuration["ApiFootball__ApiKey"] ?? string.Empty;
    client.DefaultRequestHeaders.Add("x-apisports-key", apiKey);
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<IFootballApiService>(sp => sp.GetRequiredService<FootballApiService>());

// Player service
builder.Services.AddScoped<IPlayerService, PlayerService>();

// Comparison service
builder.Services.AddScoped<IComparisonService, ComparisonService>();

// Shortlist service
builder.Services.AddScoped<IShortlistService, ShortlistService>();

var app = builder.Build();

// Log a warning if CORS origins fell back to default
var startupLogger = app.Services.GetRequiredService<ILogger<Program>>();
var configuredOrigins = app.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
if (configuredOrigins == null || configuredOrigins.Length == 0)
{
    startupLogger.LogWarning(
        "Cors:AllowedOrigins is not configured — falling back to http://localhost:3000. " +
        "Set Cors__AllowedOrigins__0 in production.");
}

// Apply EF Core migrations automatically on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Swagger — always available locally, can be disabled in production via config
var enableSwagger = app.Configuration.GetValue<bool?>("Swagger:Enabled") ?? true;
if (enableSwagger)
{
    app.MapOpenApi();
}

app.UseCors();
app.UseRateLimiter();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
   .WithName("Health")
   .WithTags("Health");

app.MapControllers();

app.Run();
