using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoutMetrics.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueConstraintPlayerSeasonStats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_PlayerSeasonStatistics_PlayerId_Season_League",
                table: "PlayerSeasonStatistics",
                columns: new[] { "PlayerId", "Season", "League" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PlayerSeasonStatistics_PlayerId_Season_League",
                table: "PlayerSeasonStatistics");
        }
    }
}
