using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GearInventoryPacking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPackingSpotLocationToPackingList : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PackingSpotLocationId",
                table: "PackingLists",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PackingLists_PackingSpotLocationId",
                table: "PackingLists",
                column: "PackingSpotLocationId");

            migrationBuilder.AddForeignKey(
                name: "FK_PackingLists_StorageLocations_PackingSpotLocationId",
                table: "PackingLists",
                column: "PackingSpotLocationId",
                principalTable: "StorageLocations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PackingLists_StorageLocations_PackingSpotLocationId",
                table: "PackingLists");

            migrationBuilder.DropIndex(
                name: "IX_PackingLists_PackingSpotLocationId",
                table: "PackingLists");

            migrationBuilder.DropColumn(
                name: "PackingSpotLocationId",
                table: "PackingLists");
        }
    }
}
