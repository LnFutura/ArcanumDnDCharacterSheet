using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arcanum.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOriginAndProficiencies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Генератор принял удаление IsPerceptionProficient и появление Gold за переименование:
            // владевшие Внимательностью получили бы 1 золотой. Здесь это два разных столбца.
            migrationBuilder.AddColumn<int>(
                name: "Gold",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Alignment",
                table: "Characters",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Appearance",
                table: "Characters",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Background",
                table: "Characters",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Biography",
                table: "Characters",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Equipment",
                table: "Characters",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "Languages",
                table: "Characters",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "Lineage",
                table: "Characters",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SkillProficiencies",
                table: "Characters",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "ToolProficiencies",
                table: "Characters",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "WeaponMasteries",
                table: "Characters",
                type: "TEXT",
                nullable: false,
                defaultValue: "[]");

            // Владение Внимательностью было отдельным флагом, теперь это один из навыков в списке.
            migrationBuilder.Sql(
                """UPDATE "Characters" SET "SkillProficiencies" = '["Perception"]' WHERE "IsPerceptionProficient" = 1;""");

            migrationBuilder.DropColumn(
                name: "IsPerceptionProficient",
                table: "Characters");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPerceptionProficient",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                """UPDATE "Characters" SET "IsPerceptionProficient" = 1 WHERE "SkillProficiencies" LIKE '%"Perception"%';""");

            migrationBuilder.DropColumn(
                name: "Alignment",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Appearance",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Background",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Biography",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Equipment",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Languages",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Lineage",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "SkillProficiencies",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "ToolProficiencies",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "WeaponMasteries",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Gold",
                table: "Characters");
        }
    }
}
