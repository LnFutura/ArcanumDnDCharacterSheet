using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arcanum.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Characters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Race = table.Column<string>(type: "TEXT", nullable: false),
                    CharacterClass = table.Column<string>(type: "TEXT", nullable: false),
                    Subclass = table.Column<string>(type: "TEXT", nullable: true),
                    Level = table.Column<int>(type: "INTEGER", nullable: false),
                    HitDie = table.Column<int>(type: "INTEGER", nullable: false),
                    ArmorClass = table.Column<int>(type: "INTEGER", nullable: false),
                    Speed = table.Column<int>(type: "INTEGER", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Abilities_Strength_Score = table.Column<int>(type: "INTEGER", nullable: false),
                    Abilities_Strength_IsSaveProficient = table.Column<bool>(type: "INTEGER", nullable: false),
                    Abilities_Dexterity_Score = table.Column<int>(type: "INTEGER", nullable: false),
                    Abilities_Dexterity_IsSaveProficient = table.Column<bool>(type: "INTEGER", nullable: false),
                    Abilities_Constitution_Score = table.Column<int>(type: "INTEGER", nullable: false),
                    Abilities_Constitution_IsSaveProficient = table.Column<bool>(type: "INTEGER", nullable: false),
                    Abilities_Intelligence_Score = table.Column<int>(type: "INTEGER", nullable: false),
                    Abilities_Intelligence_IsSaveProficient = table.Column<bool>(type: "INTEGER", nullable: false),
                    Abilities_Wisdom_Score = table.Column<int>(type: "INTEGER", nullable: false),
                    Abilities_Wisdom_IsSaveProficient = table.Column<bool>(type: "INTEGER", nullable: false),
                    Abilities_Charisma_Score = table.Column<int>(type: "INTEGER", nullable: false),
                    Abilities_Charisma_IsSaveProficient = table.Column<bool>(type: "INTEGER", nullable: false),
                    HitPoints_Current = table.Column<int>(type: "INTEGER", nullable: false),
                    HitPoints_Max = table.Column<int>(type: "INTEGER", nullable: false),
                    HitPoints_Temp = table.Column<int>(type: "INTEGER", nullable: false),
                    DeathSaves_Successes = table.Column<int>(type: "INTEGER", nullable: false),
                    DeathSaves_Failures = table.Column<int>(type: "INTEGER", nullable: false),
                    Concentration_IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    Concentration_SpellId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Spellcasting_Ability = table.Column<string>(type: "TEXT", nullable: true),
                    Spellcasting_KnownSpellIds = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Characters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Spells",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Level = table.Column<int>(type: "INTEGER", nullable: false),
                    School = table.Column<string>(type: "TEXT", nullable: false),
                    CastingTime = table.Column<string>(type: "TEXT", nullable: false),
                    Range = table.Column<string>(type: "TEXT", nullable: false),
                    Components = table.Column<string>(type: "TEXT", nullable: false),
                    Duration = table.Column<string>(type: "TEXT", nullable: false),
                    RequiresConcentration = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsRitual = table.Column<bool>(type: "INTEGER", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    Source = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Spells", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Defenses",
                columns: table => new
                {
                    DamageType = table.Column<string>(type: "TEXT", nullable: false),
                    CharacterId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Relation = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Defenses", x => new { x.CharacterId, x.DamageType });
                    table.ForeignKey(
                        name: "FK_Defenses_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Features",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    CharacterId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Features", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Features_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Resources",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Icon = table.Column<string>(type: "TEXT", nullable: false),
                    Current = table.Column<int>(type: "INTEGER", nullable: false),
                    Max = table.Column<int>(type: "INTEGER", nullable: false),
                    Recharge = table.Column<string>(type: "TEXT", nullable: false),
                    Damage = table.Column<string>(type: "TEXT", nullable: true),
                    SaveAbility = table.Column<string>(type: "TEXT", nullable: true),
                    SaveDc = table.Column<int>(type: "INTEGER", nullable: true),
                    CharacterId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Resources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Resources_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SpellSlotLevels",
                columns: table => new
                {
                    Level = table.Column<int>(type: "INTEGER", nullable: false),
                    CharacterId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Current = table.Column<int>(type: "INTEGER", nullable: false),
                    Max = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpellSlotLevels", x => new { x.CharacterId, x.Level });
                    table.ForeignKey(
                        name: "FK_SpellSlotLevels_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Features_CharacterId",
                table: "Features",
                column: "CharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_Resources_CharacterId",
                table: "Resources",
                column: "CharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_Spells_Name",
                table: "Spells",
                column: "Name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Defenses");

            migrationBuilder.DropTable(
                name: "Features");

            migrationBuilder.DropTable(
                name: "Resources");

            migrationBuilder.DropTable(
                name: "Spells");

            migrationBuilder.DropTable(
                name: "SpellSlotLevels");

            migrationBuilder.DropTable(
                name: "Characters");
        }
    }
}
