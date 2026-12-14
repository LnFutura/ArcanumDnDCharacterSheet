using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arcanum.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class FixDungeoneersPackWeight : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Справочник и миграция AddGear записывали набор с весом 65 фунтов, по таблице SRD 5.2.1 он весит 55.
            // Условие по весу оставляет строки, где игрок уже поставил своё значение.
            migrationBuilder.Sql(
                """
                UPDATE "Items" SET "Weight" = 55
                WHERE "Name" = 'Набор исследователя подземелий' AND "Weight" = 65;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Ошибочный вес при откате не возвращается.
        }
    }
}
