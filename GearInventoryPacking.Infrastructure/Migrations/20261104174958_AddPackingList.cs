using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GearInventoryPacking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPackingList : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PackingLists",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PackingSpotLocationId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PackingLists", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PackingLists_StorageLocations_PackingSpotLocationId",
                        column: x => x.PackingSpotLocationId,
                        principalTable: "StorageLocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PackingContainers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PackingListId = table.Column<int>(type: "INTEGER", nullable: false),
                    DisplayName = table.Column<string>(type: "TEXT", nullable: false),
                    Path = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    ParentPackingContainerId = table.Column<int>(type: "INTEGER", nullable: true),
                    StorageContainerId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PackingContainers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PackingContainers_Containers_StorageContainerId",
                        column: x => x.StorageContainerId,
                        principalTable: "Containers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_PackingContainers_PackingContainers_ParentPackingContainerId",
                        column: x => x.ParentPackingContainerId,
                        principalTable: "PackingContainers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PackingContainers_PackingLists_PackingListId",
                        column: x => x.PackingListId,
                        principalTable: "PackingLists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PackingListEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PackingListId = table.Column<int>(type: "INTEGER", nullable: false),
                    DisplayName = table.Column<string>(type: "TEXT", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    PackingContainerId = table.Column<int>(type: "INTEGER", nullable: true),
                    InventoryItemId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PackingListEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PackingListEntries_Items_InventoryItemId",
                        column: x => x.InventoryItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_PackingListEntries_PackingContainers_PackingContainerId",
                        column: x => x.PackingContainerId,
                        principalTable: "PackingContainers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_PackingListEntries_PackingLists_PackingListId",
                        column: x => x.PackingListId,
                        principalTable: "PackingLists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PackingContainers_PackingListId",
                table: "PackingContainers",
                column: "PackingListId");

            migrationBuilder.CreateIndex(
                name: "IX_PackingContainers_ParentPackingContainerId",
                table: "PackingContainers",
                column: "ParentPackingContainerId");

            migrationBuilder.CreateIndex(
                name: "IX_PackingContainers_Path",
                table: "PackingContainers",
                column: "Path");

            migrationBuilder.CreateIndex(
                name: "IX_PackingContainers_StorageContainerId",
                table: "PackingContainers",
                column: "StorageContainerId");

            migrationBuilder.CreateIndex(
                name: "IX_PackingListEntries_InventoryItemId",
                table: "PackingListEntries",
                column: "InventoryItemId");

            migrationBuilder.CreateIndex(
                name: "IX_PackingListEntries_PackingContainerId",
                table: "PackingListEntries",
                column: "PackingContainerId");

            migrationBuilder.CreateIndex(
                name: "IX_PackingListEntries_PackingListId",
                table: "PackingListEntries",
                column: "PackingListId");

            migrationBuilder.CreateIndex(
                name: "IX_PackingLists_PackingSpotLocationId",
                table: "PackingLists",
                column: "PackingSpotLocationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PackingListEntries");

            migrationBuilder.DropTable(
                name: "PackingContainers");

            migrationBuilder.DropTable(
                name: "PackingLists");
        }
    }
}
