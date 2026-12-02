using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoundWorldFlightPlanner.Data.Migrations
{
    /// <inheritdoc />
    public partial class MatchCrewWeightToSimBrief : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Saved aircraft still carrying the old preset figures move to pilot + wife at 200 lb each.
            // Hand-edited values are left alone.
            migrationBuilder.Sql("UPDATE Aircraft SET PilotAndPaxWeightKg = 181.437 WHERE PilotAndPaxWeightKg IN (320, 170);");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
