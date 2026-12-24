using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WeatherUserActions.Migrations
{
    /// <inheritdoc />
    public partial class KeepRatingsWhenForecastDeleted : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Ratings_Forecasts_ForecastId",
                table: "Ratings");

            migrationBuilder.DropIndex(
                name: "IX_Ratings_UserId_ForecastId",
                table: "Ratings");

            migrationBuilder.AlterColumn<int>(
                name: "ForecastId",
                table: "Ratings",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            // Added nullable first, backfilled from each rating's forecast, then made required -
            // so ratings that already exist keep their city + service instead of getting a 0.
            migrationBuilder.AddColumn<int>(
                name: "CitySiteId",
                table: "Ratings",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE r
                SET r.CitySiteId = f.CitySiteId
                FROM Ratings r
                JOIN Forecasts f ON f.ForecastId = r.ForecastId;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "CitySiteId",
                table: "Ratings",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ratings_CitySiteId",
                table: "Ratings",
                column: "CitySiteId");

            migrationBuilder.CreateIndex(
                name: "IX_Ratings_UserId_ForecastId",
                table: "Ratings",
                columns: new[] { "UserId", "ForecastId" },
                unique: true,
                filter: "[ForecastId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Ratings_CitySites_CitySiteId",
                table: "Ratings",
                column: "CitySiteId",
                principalTable: "CitySites",
                principalColumn: "CitySiteId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Ratings_Forecasts_ForecastId",
                table: "Ratings",
                column: "ForecastId",
                principalTable: "Forecasts",
                principalColumn: "ForecastId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Ratings_CitySites_CitySiteId",
                table: "Ratings");

            migrationBuilder.DropForeignKey(
                name: "FK_Ratings_Forecasts_ForecastId",
                table: "Ratings");

            migrationBuilder.DropIndex(
                name: "IX_Ratings_CitySiteId",
                table: "Ratings");

            migrationBuilder.DropIndex(
                name: "IX_Ratings_UserId_ForecastId",
                table: "Ratings");

            migrationBuilder.DropColumn(
                name: "CitySiteId",
                table: "Ratings");

            // ForecastId can't become required again while unlinked ratings exist.
            migrationBuilder.Sql("DELETE FROM Ratings WHERE ForecastId IS NULL;");

            migrationBuilder.AlterColumn<int>(
                name: "ForecastId",
                table: "Ratings",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ratings_UserId_ForecastId",
                table: "Ratings",
                columns: new[] { "UserId", "ForecastId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Ratings_Forecasts_ForecastId",
                table: "Ratings",
                column: "ForecastId",
                principalTable: "Forecasts",
                principalColumn: "ForecastId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
