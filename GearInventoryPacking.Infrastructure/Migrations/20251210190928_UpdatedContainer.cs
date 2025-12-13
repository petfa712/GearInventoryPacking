using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GearInventoryPacking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdatedContainer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SecondaryLocationInfo",
                table: "Containers");

            migrationBuilder.RenameColumn(
                name: "Label",
                table: "Containers",
                newName: "Name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Name",
                table: "Containers",
                newName: "Label");

            migrationBuilder.AddColumn<string>(
                name: "SecondaryLocationInfo",
                table: "Containers",
                type: "TEXT",
                nullable: true);
        }
    }
}
