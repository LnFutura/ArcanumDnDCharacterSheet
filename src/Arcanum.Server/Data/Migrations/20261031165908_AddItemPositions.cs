using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arcanum.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddItemPositions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Position",
                table: "Resources",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Position",
                table: "Features",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Position",
                table: "Defenses",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Position",
                table: "Resources");

            migrationBuilder.DropColumn(
                name: "Position",
                table: "Features");

            migrationBuilder.DropColumn(
                name: "Position",
                table: "Defenses");
        }
    }
}
