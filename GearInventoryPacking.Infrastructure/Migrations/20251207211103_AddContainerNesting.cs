using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GearInventoryPacking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddContainerNesting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CurrentParentContainerId",
                table: "Containers",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DefaultParentContainerId",
                table: "Containers",
                type: "INTEGER",
                nullable: true);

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
                name: "IX_Containers_CurrentParentContainerId",
                table: "Containers",
                column: "CurrentParentContainerId");

            migrationBuilder.CreateIndex(
                name: "IX_Containers_DefaultParentContainerId",
                table: "Containers",
                column: "DefaultParentContainerId");

            migrationBuilder.CreateIndex(
                name: "IX_StorageContainerStorageContainer_DefaultContainersId",
                table: "StorageContainerStorageContainer",
                column: "DefaultContainersId");

            migrationBuilder.AddForeignKey(
                name: "FK_Containers_Containers_CurrentParentContainerId",
                table: "Containers",
                column: "CurrentParentContainerId",
                principalTable: "Containers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Containers_Containers_DefaultParentContainerId",
                table: "Containers",
                column: "DefaultParentContainerId",
                principalTable: "Containers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Containers_Containers_CurrentParentContainerId",
                table: "Containers");

            migrationBuilder.DropForeignKey(
                name: "FK_Containers_Containers_DefaultParentContainerId",
                table: "Containers");

            migrationBuilder.DropTable(
                name: "StorageContainerStorageContainer");

            migrationBuilder.DropIndex(
                name: "IX_Containers_CurrentParentContainerId",
                table: "Containers");

            migrationBuilder.DropIndex(
                name: "IX_Containers_DefaultParentContainerId",
                table: "Containers");

            migrationBuilder.DropColumn(
                name: "CurrentParentContainerId",
                table: "Containers");

            migrationBuilder.DropColumn(
                name: "DefaultParentContainerId",
                table: "Containers");
        }
    }
}
