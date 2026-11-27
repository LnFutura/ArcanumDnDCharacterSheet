using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arcanum.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignAndPerception : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Campaign",
                table: "Characters",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPerceptionProficient",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Spellcasting_RestoresSlotsOnShortRest",
                table: "Characters",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Campaign",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "IsPerceptionProficient",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Spellcasting_RestoresSlotsOnShortRest",
                table: "Characters");
        }
    }
}
