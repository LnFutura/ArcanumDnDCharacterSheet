using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arcanum.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class Rules2024 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Race",
                table: "Characters",
                newName: "Species");

            migrationBuilder.AddColumn<bool>(
                name: "Turn_SlotSpent",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ArmorClassBonus",
                table: "Spells",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "AttackDie",
                table: "Spells",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SaveDie",
                table: "Spells",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FreeSpellId",
                table: "Resources",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AttacksPerAction",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "GainsInspirationOnLongRest",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasHeroicInspiration",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SaveBonusAbility",
                table: "Characters",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Turn_ActionUsed",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Turn_BonusActionUsed",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Turn_ReactionUsed",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ActiveEffects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    SourceId = table.Column<Guid>(type: "TEXT", nullable: true),
                    IsConcentration = table.Column<bool>(type: "INTEGER", nullable: false),
                    DurationMinutes = table.Column<int>(type: "INTEGER", nullable: true),
                    ArmorClassBonus = table.Column<int>(type: "INTEGER", nullable: false),
                    MeleeAttackBonus = table.Column<int>(type: "INTEGER", nullable: false),
                    AttackDie = table.Column<string>(type: "TEXT", nullable: true),
                    SaveDie = table.Column<string>(type: "TEXT", nullable: true),
                    CharacterId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActiveEffects", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActiveEffects_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ArmorParts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Value = table.Column<int>(type: "INTEGER", nullable: false),
                    CharacterId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArmorParts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ArmorParts_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SpecialActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Icon = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    Kind = table.Column<string>(type: "TEXT", nullable: true),
                    ResourceId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Cost = table.Column<int>(type: "INTEGER", nullable: false),
                    IsHealing = table.Column<bool>(type: "INTEGER", nullable: false),
                    EffectMinutes = table.Column<int>(type: "INTEGER", nullable: true),
                    MeleeBonusAbility = table.Column<string>(type: "TEXT", nullable: true),
                    CharacterId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecialActions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpecialActions_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Weapons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Ability = table.Column<string>(type: "TEXT", nullable: false),
                    IsProficient = table.Column<bool>(type: "INTEGER", nullable: false),
                    DamageDice = table.Column<string>(type: "TEXT", nullable: false),
                    DamageType = table.Column<string>(type: "TEXT", nullable: false),
                    IsMelee = table.Column<bool>(type: "INTEGER", nullable: false),
                    Range = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    CharacterId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Weapons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Weapons_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActiveEffects_CharacterId",
                table: "ActiveEffects",
                column: "CharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_ArmorParts_CharacterId",
                table: "ArmorParts",
                column: "CharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecialActions_CharacterId",
                table: "SpecialActions",
                column: "CharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_Weapons_CharacterId",
                table: "Weapons",
                column: "CharacterId");

            // Класс брони теперь складывается из слагаемых: старое значение становится одним слагаемым.
            migrationBuilder.Sql("""
                INSERT INTO ArmorParts (Id, CharacterId, Name, Value, Position)
                SELECT upper(hex(randomblob(4)) || '-' || hex(randomblob(2)) || '-4' || substr(hex(randomblob(2)), 2)
                           || '-8' || substr(hex(randomblob(2)), 2) || '-' || hex(randomblob(6))),
                       Id, 'Доспех', ArmorClass, 0
                FROM Characters;
                """);

            migrationBuilder.DropColumn(
                name: "ArmorClass",
                table: "Characters");

            // Справочник сменил редакцию: записи 2014 убираются, при запуске SrdImport загрузит 2024.
            migrationBuilder.Sql("DELETE FROM Spells WHERE Source = 'Srd';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActiveEffects");

            migrationBuilder.DropTable(
                name: "ArmorParts");

            migrationBuilder.DropTable(
                name: "SpecialActions");

            migrationBuilder.DropTable(
                name: "Weapons");

            migrationBuilder.DropColumn(
                name: "ArmorClassBonus",
                table: "Spells");

            migrationBuilder.DropColumn(
                name: "AttackDie",
                table: "Spells");

            migrationBuilder.DropColumn(
                name: "SaveDie",
                table: "Spells");

            migrationBuilder.DropColumn(
                name: "FreeSpellId",
                table: "Resources");

            migrationBuilder.DropColumn(
                name: "AttacksPerAction",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "GainsInspirationOnLongRest",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "HasHeroicInspiration",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "SaveBonusAbility",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Turn_ActionUsed",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Turn_BonusActionUsed",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Turn_ReactionUsed",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Turn_SlotSpent",
                table: "Characters");

            migrationBuilder.AddColumn<int>(
                name: "ArmorClass",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: 10);

            migrationBuilder.RenameColumn(
                name: "Species",
                table: "Characters",
                newName: "Race");
        }
    }
}
