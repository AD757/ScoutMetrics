using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoutMetrics.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddStatColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "DribbleSuccessRate",
                table: "PlayerSeasonStatistics",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "KeyPassesPerGame",
                table: "PlayerSeasonStatistics",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Rating",
                table: "PlayerSeasonStatistics",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ShotsTotalPerGame",
                table: "PlayerSeasonStatistics",
                type: "double precision",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DribbleSuccessRate",
                table: "PlayerSeasonStatistics");

            migrationBuilder.DropColumn(
                name: "KeyPassesPerGame",
                table: "PlayerSeasonStatistics");

            migrationBuilder.DropColumn(
                name: "Rating",
                table: "PlayerSeasonStatistics");

            migrationBuilder.DropColumn(
                name: "ShotsTotalPerGame",
                table: "PlayerSeasonStatistics");
        }
    }
}
