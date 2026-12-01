using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arcanum.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPreparedSpells : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Spellcasting_PreparedLimit",
                table: "Characters",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Spellcasting_PreparedSpellIds",
                table: "Characters",
                type: "TEXT",
                nullable: true);

            // Колдовство лежит в столбцах самого персонажа и считается отсутствующим, если хотя бы один
            // его обязательный столбец пуст. Без этой строки у всех уже сохранённых заклинателей колдовство
            // пропало бы при первом чтении, а при следующем сохранении стёрлось бы совсем.
            migrationBuilder.Sql(
                """UPDATE "Characters" SET "Spellcasting_PreparedLimit" = 0, "Spellcasting_PreparedSpellIds" = '[]' WHERE "Spellcasting_Ability" IS NOT NULL;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Spellcasting_PreparedLimit",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Spellcasting_PreparedSpellIds",
                table: "Characters");
        }
    }
}
