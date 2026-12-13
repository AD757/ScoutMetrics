using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoutMetrics.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Remove duplicate PlayerSeasonStatistics rows before adding unique constraint.
            // Keep the row with the highest Id for each (PlayerId, ClubId, Season) combination.
            migrationBuilder.Sql(@"
                DELETE FROM ""PlayerSeasonStatistics""
                WHERE ""Id"" NOT IN (
                    SELECT MAX(""Id"")
                    FROM ""PlayerSeasonStatistics""
                    GROUP BY ""PlayerId"", ""ClubId"", ""Season""
                );
            ");

            // Remove duplicate ShortlistEntries rows before adding unique constraint.
            // Keep the entry with the latest AddedAt (highest Id as tiebreaker) per PlayerId.
            migrationBuilder.Sql(@"
                DELETE FROM ""ShortlistEntries""
                WHERE ""Id"" NOT IN (
                    SELECT DISTINCT ON (""PlayerId"") ""Id""
                    FROM ""ShortlistEntries""
                    ORDER BY ""PlayerId"", ""AddedAt"" DESC, ""Id"" DESC
                );
            ");

            migrationBuilder.DropIndex(
                name: "IX_ShortlistEntries_PlayerId",
                table: "ShortlistEntries");

            migrationBuilder.DropIndex(
                name: "IX_PlayerSeasonStatistics_PlayerId_Season",
                table: "PlayerSeasonStatistics");

            migrationBuilder.CreateIndex(
                name: "IX_ShortlistEntries_PlayerId",
                table: "ShortlistEntries",
                column: "PlayerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerSeasonStatistics_PlayerId_ClubId_Season",
                table: "PlayerSeasonStatistics",
                columns: new[] { "PlayerId", "ClubId", "Season" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShortlistEntries_PlayerId",
                table: "ShortlistEntries");

            migrationBuilder.DropIndex(
                name: "IX_PlayerSeasonStatistics_PlayerId_ClubId_Season",
                table: "PlayerSeasonStatistics");

            migrationBuilder.CreateIndex(
                name: "IX_ShortlistEntries_PlayerId",
                table: "ShortlistEntries",
                column: "PlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerSeasonStatistics_PlayerId_Season",
                table: "PlayerSeasonStatistics",
                columns: new[] { "PlayerId", "Season" });
        }
    }
}
