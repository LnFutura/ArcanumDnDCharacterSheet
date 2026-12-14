using System;
using System.Globalization;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arcanum.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGear : Migration
    {
        // Вещи стартовых наборов, какими их записывал мастер создания до этой миграции: одной строкой.
        // Таблица повторена здесь, а не взята из справочника: миграция должна давать тот же результат,
        // даже когда справочник изменится.
        private static readonly (string Old, string Name, string Category, double Weight, int Quantity)[] KnownItems =
        [
            ("Набор путешественника", "Набор путешественника", "Gear", 55, 1),
            ("Набор исследователя подземелий", "Набор исследователя подземелий", "Gear", 65, 1),
            ("Набор священника", "Набор священника", "Gear", 29, 1),
            ("Набор учёного", "Набор учёного", "Gear", 22, 1),
            ("Набор взломщика", "Набор взломщика", "Gear", 42, 1),
            ("Набор артиста", "Набор артиста", "Gear", 58.5, 1),
            ("Священный символ", "Священный символ", "Trinket", 1, 1),
            ("Друидическая фокусировка (веточка омелы)", "Друидическая фокусировка (веточка омелы)", "Trinket", 0, 1),
            ("Магическая фокусировка (кристалл)", "Магическая фокусировка (кристалл)", "Trinket", 1, 1),
            ("Магическая фокусировка (сфера)", "Магическая фокусировка (сфера)", "Trinket", 3, 1),
            ("20 стрел", "Стрелы", "Supplies", 0.05, 20),
            ("Набор лекаря", "Набор лекаря", "Supplies", 3, 1),
            ("Колчан", "Колчан", "Gear", 1, 1),
            ("Мантия", "Мантия", "Gear", 4, 1),
            ("Дорожная одежда", "Дорожная одежда", "Gear", 4, 1),
            ("Ломик", "Ломик", "Gear", 5, 1),
            ("2 кошеля", "Кошель", "Gear", 1, 2),
            ("Книга заклинаний", "Книга заклинаний", "Papers", 3, 1),
            ("Книга (молитвы)", "Книга (молитвы)", "Papers", 5, 1),
            ("Книга (история)", "Книга (история)", "Papers", 5, 1),
            ("Книга (оккультные знания)", "Книга (оккультные знания)", "Papers", 5, 1),
            ("Пергамент (10 листов)", "Пергамент", "Papers", 0, 10),
            ("Пергамент (8 листов)", "Пергамент", "Papers", 0, 8),
            ("Воровские инструменты", "Воровские инструменты", "Tools", 1, 1),
            ("Набор травника", "Набор травника", "Tools", 3, 1),
            ("Каллиграфические принадлежности", "Каллиграфические принадлежности", "Tools", 5, 1),
            ("Музыкальный инструмент на выбор", "Музыкальный инструмент на выбор", "Tools", 0, 1),
            ("Инструменты ремесленника или музыкальный инструмент на выбор", "Инструменты ремесленника или музыкальный инструмент на выбор", "Tools", 0, 1),
            ("Игровой набор", "Игровой набор", "Tools", 0, 1),
        ];

        // Вес оружия из таблицы SRD 5.2.1: до этой миграции он не хранился.
        private static readonly (string Name, double Weight)[] WeaponWeights =
        [
            ("Дубинка", 2), ("Кинжал", 1), ("Палица", 10), ("Ручной топор", 2), ("Метательное копьё", 2),
            ("Лёгкий молот", 2), ("Булава", 4), ("Боевой посох", 4), ("Серп", 2), ("Копьё", 3),
            ("Дротик", 0.25), ("Лёгкий арбалет", 5), ("Короткий лук", 2),
            ("Боевой топор", 4), ("Цеп", 2), ("Глефа", 6), ("Секира", 7), ("Двуручный меч", 6), ("Алебарда", 6),
            ("Кавалерийское копьё", 6), ("Длинный меч", 3), ("Двуручный молот", 10), ("Моргенштерн", 4), ("Пика", 18),
            ("Рапира", 2), ("Скимитар", 3), ("Короткий меч", 2), ("Трезубец", 4), ("Боевой молот", 5),
            ("Боевая кирка", 2), ("Кнут", 3),
            ("Духовая трубка", 1), ("Ручной арбалет", 3), ("Тяжёлый арбалет", 18), ("Длинный лук", 2),
            ("Мушкет", 10), ("Пистолет", 3),
        ];

        private static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Порядок важен: сначала новые столбцы и таблицы, затем перенос данных, и только потом
            // удаление старого. Заготовка EF начинала с удаления и потеряла бы доспехи и вещи.

            migrationBuilder.RenameColumn(
                name: "Gold",
                table: "Characters",
                newName: "Coins_Gold");

            migrationBuilder.AddColumn<int>(
                name: "Coins_Copper",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Coins_Platinum",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Coins_Silver",
                table: "Characters",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "UnarmoredDefenseAbility",
                table: "Characters",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsAttuned",
                table: "Weapons",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            // Уже заведённое оружие остаётся в руках и в одном экземпляре: иначе оно пропало бы с экрана «Бой».
            migrationBuilder.AddColumn<bool>(
                name: "IsEquipped",
                table: "Weapons",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "Quantity",
                table: "Weapons",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresAttunement",
                table: "Weapons",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<double>(
                name: "Weight",
                table: "Weapons",
                type: "REAL",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.CreateTable(
                name: "Armor",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Kind = table.Column<string>(type: "TEXT", nullable: false),
                    ArmorClass = table.Column<int>(type: "INTEGER", nullable: false),
                    Dexterity = table.Column<string>(type: "TEXT", nullable: false),
                    HasStealthDisadvantage = table.Column<bool>(type: "INTEGER", nullable: false),
                    CharacterId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    Weight = table.Column<double>(type: "REAL", nullable: false),
                    IsEquipped = table.Column<bool>(type: "INTEGER", nullable: false),
                    RequiresAttunement = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsAttuned = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Armor", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Armor_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Category = table.Column<string>(type: "TEXT", nullable: false),
                    CharacterId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    Weight = table.Column<double>(type: "REAL", nullable: false),
                    IsEquipped = table.Column<bool>(type: "INTEGER", nullable: false),
                    RequiresAttunement = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsAttuned = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Items_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Armor_CharacterId",
                table: "Armor",
                column: "CharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_CharacterId",
                table: "Items",
                column: "CharacterId");

            // Защита без доспехов раньше была готовыми слагаемыми «Телосложение» или «Мудрость».
            // Теперь это свойство персонажа; класс учитывается на случай, когда слагаемого не было,
            // потому что персонаж в доспехе или модификатор был нулевым.
            migrationBuilder.Sql("""
                UPDATE "Characters" SET "UnarmoredDefenseAbility" = CASE
                    WHEN "CharacterClass" = 'Варвар' OR EXISTS (
                        SELECT 1 FROM "ArmorParts" p WHERE p."CharacterId" = "Characters"."Id" AND p."Name" = 'Телосложение') THEN 'Constitution'
                    WHEN "CharacterClass" = 'Монах' OR EXISTS (
                        SELECT 1 FROM "ArmorParts" p WHERE p."CharacterId" = "Characters"."Id" AND p."Name" = 'Мудрость') THEN 'Wisdom'
                END;
                """);

            // Слагаемые класса брони становятся доспехами. Слагаемые характеристик и основа «без доспехов»
            // не переносятся: их теперь считает домен. Сколько Ловкости пропускает доспех, раньше не хранилось,
            // поэтому берётся по названию; у незнакомого доспеха — по тому, было ли слагаемое «Ловкость».
            migrationBuilder.Sql("""
                INSERT INTO "Armor" ("Id", "CharacterId", "Position", "Name", "Description", "Quantity", "Weight",
                                     "IsEquipped", "RequiresAttunement", "IsAttuned", "Kind", "ArmorClass", "Dexterity", "HasStealthDisadvantage")
                SELECT p."Id", p."CharacterId", p."Position", p."Name", '', 1,
                    CASE p."Name"
                        WHEN 'Щит' THEN 6
                        WHEN 'Кожаный доспех' THEN 10
                        WHEN 'Проклёпанный кожаный доспех' THEN 13
                        WHEN 'Кольчужная рубаха' THEN 20
                        WHEN 'Нагрудник' THEN 20
                        WHEN 'Кольчуга' THEN 55
                        ELSE 0
                    END,
                    1, 0, 0,
                    CASE WHEN p."Name" = 'Щит' THEN 'Shield' WHEN p."Value" >= 10 THEN 'Body' ELSE 'Bonus' END,
                    p."Value",
                    CASE
                        WHEN p."Name" IN ('Кожаный доспех', 'Проклёпанный кожаный доспех') THEN 'Full'
                        WHEN p."Name" IN ('Кольчужная рубаха', 'Нагрудник') THEN 'UpToTwo'
                        WHEN p."Name" = 'Кольчуга' THEN 'None'
                        WHEN p."Value" >= 10 AND EXISTS (
                            SELECT 1 FROM "ArmorParts" d WHERE d."CharacterId" = p."CharacterId" AND d."Name" = 'Ловкость') THEN 'Full'
                        ELSE 'None'
                    END,
                    CASE WHEN p."Name" = 'Кольчуга' THEN 1 ELSE 0 END
                FROM "ArmorParts" p
                WHERE p."Name" NOT IN ('Ловкость', 'Телосложение', 'Мудрость', 'Защита без доспехов', 'Без доспехов');
                """);

            // Снаряжение лежало списком строк в JSON. Каждая строка становится вещью со своим номером,
            // записанным так же, как его пишет EF: заглавными буквами. Пустой столбец — не JSON, отсюда проверка.
            migrationBuilder.Sql("""
                INSERT INTO "Items" ("Id", "CharacterId", "Position", "Name", "Description", "Quantity", "Weight",
                                     "IsEquipped", "RequiresAttunement", "IsAttuned", "Category")
                SELECT hex(randomblob(4)) || '-' || hex(randomblob(2)) || '-4' || substr(hex(randomblob(2)), 2)
                           || '-A' || substr(hex(randomblob(2)), 2) || '-' || hex(randomblob(6)),
                       c."Id", e."key", e."value", '', 1, 0, 0, 0, 0, 'Gear'
                FROM "Characters" c,
                     json_each(CASE WHEN json_valid(c."Equipment") THEN c."Equipment" ELSE '[]' END) e;
                """);

            foreach (var item in KnownItems)
            {
                migrationBuilder.Sql($"""
                    UPDATE "Items"
                    SET "Name" = '{item.Name}', "Category" = '{item.Category}', "Weight" = {Number(item.Weight)},
                        "Quantity" = {item.Quantity}, "IsEquipped" = {(item.Category == "Trinket" ? 1 : 0)}
                    WHERE "Name" = '{item.Old}';
                    """);
            }

            // Запас оружия мастер создания писал в описание: «В запасе: 4.» Теперь это количество.
            migrationBuilder.Sql("""
                UPDATE "Weapons"
                SET "Quantity" = max(1, CAST(substr("Description", instr("Description", 'В запасе: ') + 10) AS INTEGER))
                WHERE instr("Description", 'В запасе: ') > 0;
                """);
            migrationBuilder.Sql("""
                UPDATE "Weapons"
                SET "Description" = trim(replace(replace("Description", 'В запасе: ' || "Quantity" || '.', ''), '  ', ' '))
                WHERE instr("Description", 'В запасе: ') > 0;
                """);

            foreach (var weapon in WeaponWeights)
            {
                migrationBuilder.Sql($"""UPDATE "Weapons" SET "Weight" = {Number(weapon.Weight)} WHERE "Name" = '{weapon.Name}';""");
            }

            migrationBuilder.DropTable(
                name: "ArmorParts");

            migrationBuilder.DropColumn(
                name: "Equipment",
                table: "Characters");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Возвращается только схема: доспехи и вещи обратно в старый вид не переводятся.
            migrationBuilder.DropTable(
                name: "Armor");

            migrationBuilder.DropTable(
                name: "Items");

            migrationBuilder.DropColumn(
                name: "IsAttuned",
                table: "Weapons");

            migrationBuilder.DropColumn(
                name: "IsEquipped",
                table: "Weapons");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "Weapons");

            migrationBuilder.DropColumn(
                name: "RequiresAttunement",
                table: "Weapons");

            migrationBuilder.DropColumn(
                name: "Weight",
                table: "Weapons");

            migrationBuilder.DropColumn(
                name: "Coins_Copper",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Coins_Platinum",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Coins_Silver",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "UnarmoredDefenseAbility",
                table: "Characters");

            migrationBuilder.RenameColumn(
                name: "Coins_Gold",
                table: "Characters",
                newName: "Gold");

            migrationBuilder.AddColumn<string>(
                name: "Equipment",
                table: "Characters",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "ArmorParts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CharacterId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false),
                    Value = table.Column<int>(type: "INTEGER", nullable: false)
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

            migrationBuilder.CreateIndex(
                name: "IX_ArmorParts_CharacterId",
                table: "ArmorParts",
                column: "CharacterId");
        }
    }
}
