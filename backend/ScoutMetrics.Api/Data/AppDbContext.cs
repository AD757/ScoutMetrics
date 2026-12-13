using Microsoft.EntityFrameworkCore;
using ScoutMetrics.Api.Data.Entities;

namespace ScoutMetrics.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Player> Players => Set<Player>();
    public DbSet<Club> Clubs => Set<Club>();
    public DbSet<PlayerSeasonStatistic> PlayerSeasonStatistics => Set<PlayerSeasonStatistic>();
    public DbSet<ShortlistEntry> ShortlistEntries => Set<ShortlistEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Player>(entity =>
        {
            entity.HasIndex(p => p.ExternalPlayerId).IsUnique();
        });

        modelBuilder.Entity<Club>(entity =>
        {
            entity.HasIndex(c => c.ExternalClubId).IsUnique();
        });

        modelBuilder.Entity<PlayerSeasonStatistic>(entity =>
        {
            entity.HasIndex(s => new { s.PlayerId, s.ClubId, s.Season }).IsUnique();
            entity.HasIndex(s => new { s.PlayerId, s.Season, s.League }).IsUnique();

            entity.HasOne(s => s.Player)
                  .WithMany()
                  .HasForeignKey(s => s.PlayerId);

            entity.HasOne(s => s.Club)
                  .WithMany()
                  .HasForeignKey(s => s.ClubId);
        });

        modelBuilder.Entity<ShortlistEntry>(entity =>
        {
            entity.HasIndex(e => e.PlayerId).IsUnique();

            entity.HasOne(e => e.Player)
                  .WithMany()
                  .HasForeignKey(e => e.PlayerId);
        });
    }
}
