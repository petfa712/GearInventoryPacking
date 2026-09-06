using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GearInventoryPacking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMaterializedPathIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StorageContainerStorageContainer");

            migrationBuilder.CreateIndex(
                name: "IX_Items_CurrentPath",
                table: "Items",
                column: "CurrentPath");

            migrationBuilder.CreateIndex(
                name: "IX_Items_DefaultPath",
                table: "Items",
                column: "DefaultPath");

            migrationBuilder.CreateIndex(
                name: "IX_Containers_CurrentPath",
                table: "Containers",
                column: "CurrentPath");

            migrationBuilder.CreateIndex(
                name: "IX_Containers_DefaultPath",
                table: "Containers",
                column: "DefaultPath");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Items_CurrentPath",
                table: "Items");

            migrationBuilder.DropIndex(
                name: "IX_Items_DefaultPath",
                table: "Items");

            migrationBuilder.DropIndex(
                name: "IX_Containers_CurrentPath",
                table: "Containers");

            migrationBuilder.DropIndex(
                name: "IX_Containers_DefaultPath",
                table: "Containers");

            migrationBuilder.CreateTable(
                name: "StorageContainerStorageContainer",
                columns: table => new
                {
                    CurrentStorageContainersId = table.Column<int>(type: "INTEGER", nullable: false),
                    DefaultContainersId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StorageContainerStorageContainer", x => new { x.CurrentStorageContainersId, x.DefaultContainersId });
                    table.ForeignKey(
                        name: "FK_StorageContainerStorageContainer_Containers_CurrentStorageContainersId",
                        column: x => x.CurrentStorageContainersId,
                        principalTable: "Containers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StorageContainerStorageContainer_Containers_DefaultContainersId",
                        column: x => x.DefaultContainersId,
                        principalTable: "Containers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StorageContainerStorageContainer_DefaultContainersId",
                table: "StorageContainerStorageContainer",
                column: "DefaultContainersId");
        }
    }
}
