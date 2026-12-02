using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoundWorldFlightPlanner.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStartingCargo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "AcquiredOnLegId",
                table: "CargoItems",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AddColumn<int>(
                name: "ItineraryId",
                table: "CargoItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CargoItems_ItineraryId",
                table: "CargoItems",
                column: "ItineraryId");

            migrationBuilder.AddForeignKey(
                name: "FK_CargoItems_Itineraries_ItineraryId",
                table: "CargoItems",
                column: "ItineraryId",
                principalTable: "Itineraries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CargoItems_Itineraries_ItineraryId",
                table: "CargoItems");

            migrationBuilder.DropIndex(
                name: "IX_CargoItems_ItineraryId",
                table: "CargoItems");

            migrationBuilder.DropColumn(
                name: "ItineraryId",
                table: "CargoItems");

            migrationBuilder.AlterColumn<int>(
                name: "AcquiredOnLegId",
                table: "CargoItems",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);
        }
    }
}
