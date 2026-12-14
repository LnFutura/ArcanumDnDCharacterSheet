using Arcanum.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Arcanum.Tests.Server;

public class AppDbContextTests
{
    [Fact]
    public void Character_SurvivesSaveAndLoad()
    {
        using var database = new TestDatabase();
        var original = DemoCharacters.Aldric();

        using (var context = database.CreateContext())
        {
            context.Characters.Add(original);
            context.SaveChanges();
        }

        using (var context = database.CreateContext())
        {
            var loaded = context.Characters.Single(c => c.Id == original.Id);

            Assert.Equal(original.Name, loaded.Name);
            Assert.Equal(original.Subclass, loaded.Subclass);
            Assert.Equal(16, loaded.Abilities.Charisma.Score);
            Assert.True(loaded.Abilities.Wisdom.IsSaveProficient);
            Assert.False(loaded.Abilities.Strength.IsSaveProficient);
            Assert.Equal(47, loaded.HitPoints.Current);
            Assert.Equal(5, loaded.HitPoints.Temp);
            Assert.Equal(AbilityType.Charisma, loaded.Spellcasting!.Ability);
            Assert.Equal(original.Spellcasting!.KnownSpellIds, loaded.Spellcasting.KnownSpellIds);
            Assert.Equal(2, loaded.Spellcasting.SlotLevels.Count);
            Assert.Equal(3, loaded.Spellcasting.Slot(1)!.Current);
            Assert.Equal(3, loaded.Resources.Count);
            Assert.Equal(4, loaded.Features.Count);
            Assert.Equal(18, loaded.ArmorClass);
            Assert.Equal(2, loaded.Weapons.Count);
            Assert.Equal(3, loaded.SpecialActions.Count);
            Assert.Equal(AbilityType.Charisma, loaded.SaveBonusAbility);
            Assert.True(loaded.HasHeroicInspiration);
            Assert.Equal(Spell.SrdId("divine-smite"), loaded.Resources.Single(r => r.Name == "Кара паладина").FreeSpellId);
            Assert.Contains(loaded.Defenses, d => d.DamageType == DamageType.Cold && d.Relation == DamageRelation.Vulnerable);

            // Производные значения считаются из загруженной базы так же, как из исходной.
            Assert.Equal(original.SpellSaveDc, loaded.SpellSaveDc);
        }
    }

    [Fact]
    public void NonCaster_LoadsWithoutSpellcasting()
    {
        using var database = new TestDatabase();
        var fighter = DemoCharacters.Aldric();
        fighter.Spellcasting = null;

        using (var context = database.CreateContext())
        {
            context.Characters.Add(fighter);
            context.SaveChanges();
        }

        using (var context = database.CreateContext())
        {
            Assert.Null(context.Characters.Single().Spellcasting);
        }
    }

    [Fact]
    public void EnumsAreStoredAsText()
    {
        using var database = new TestDatabase();
        using (var context = database.CreateContext())
        {
            context.Characters.Add(DemoCharacters.Aldric());
            context.SaveChanges();
        }

        using var check = database.CreateContext();
        var relations = check.Database
            .SqlQueryRaw<string>("SELECT Relation AS Value FROM Defenses ORDER BY Relation")
            .ToList();
        Assert.Equal(["Immune", "Resist", "Vulnerable"], relations);
    }

    [Fact]
    public void OriginFieldsAndLists_SurviveSaveAndLoad()
    {
        using var database = new TestDatabase();
        var original = DemoCharacters.Aldric();
        original.Background = "Солдат";
        original.Lineage = "Красный дракон";
        original.Alignment = "Законно-добрый";
        original.Appearance = "Шрам через бровь";
        original.Biography = "Вырос при храме.";
        original.Coins = new() { Platinum = 1, Gold = 9, Silver = 4, Copper = 30 };
        original.SkillProficiencies = [Skill.Athletics, Skill.SleightOfHand];
        original.SkillExpertise = [Skill.SleightOfHand];
        original.ToolProficiencies = ["Игровой набор"];
        original.Languages = ["Общий", "Драконий"];
        original.WeaponMasteries = ["Длинный меч", "Метательное копьё"];

        using (var context = database.CreateContext())
        {
            context.Characters.Add(original);
            context.SaveChanges();
        }

        using (var context = database.CreateContext())
        {
            var loaded = context.Characters.Single(c => c.Id == original.Id);

            Assert.Equal("Солдат", loaded.Background);
            Assert.Equal("Красный дракон", loaded.Lineage);
            Assert.Equal("Законно-добрый", loaded.Alignment);
            Assert.Equal("Шрам через бровь", loaded.Appearance);
            Assert.Equal("Вырос при храме.", loaded.Biography);
            Assert.Equal((1, 9, 4, 30), (loaded.Coins.Platinum, loaded.Coins.Gold, loaded.Coins.Silver, loaded.Coins.Copper));
            Assert.Equal([Skill.Athletics, Skill.SleightOfHand], loaded.SkillProficiencies);
            Assert.Equal([Skill.SleightOfHand], loaded.SkillExpertise);
            Assert.Equal(["Игровой набор"], loaded.ToolProficiencies);
            Assert.Equal(["Общий", "Драконий"], loaded.Languages);
            Assert.Equal(["Длинный меч", "Метательное копьё"], loaded.WeaponMasteries);
        }

        // Навыки лежат названиями, как и остальные перечисления: перестановка вариантов в коде их не перепутает.
        using var check = database.CreateContext();
        var stored = check.Database.SqlQueryRaw<string>("SELECT SkillProficiencies AS Value FROM Characters").Single();
        Assert.Equal("[\"Athletics\",\"SleightOfHand\"]", stored);
    }

    [Fact]
    public void CasterSavedBeforePreparedSpells_KeepsSpellcastingAfterMigration()
    {
        // Откат на шаг назад и повтор миграции воспроизводят базу, где заклинатель сохранён до появления
        // отметок «подготовлено»: новые столбцы у его строки появляются пустыми, и миграция должна их заполнить.
        using var database = new TestDatabase();
        var aldric = DemoCharacters.Aldric();
        var fighter = DemoCharacters.Aldric();
        fighter.Id = Guid.NewGuid();
        fighter.Spellcasting = null;
        fighter.Resources.RemoveAll(r => r.FreeSpellId is not null);
        using (var context = database.CreateContext())
        {
            context.Characters.AddRange(aldric, fighter);
            context.SaveChanges();

            var migrator = context.GetService<IMigrator>();
            migrator.Migrate("AddSkillExpertise");
            migrator.Migrate();
        }

        using var check = database.CreateContext();
        var loaded = check.Characters.Single(c => c.Id == aldric.Id);

        Assert.NotNull(loaded.Spellcasting);
        Assert.Equal(6, loaded.Spellcasting.KnownSpellIds.Count);
        Assert.Equal(2, loaded.Spellcasting.SlotLevels.Count);
        Assert.Equal(0, loaded.Spellcasting.PreparedLimit);
        Assert.Empty(loaded.Spellcasting.PreparedSpellIds);
        Assert.Empty(loaded.Validate());

        // Тому, кто не колдует, колдовство при этом не приписывается.
        Assert.Null(check.Characters.Single(c => c.Id == fighter.Id).Spellcasting);
    }

    [Fact]
    public void DeletingCharacter_RemovesAllItsParts()
    {
        using var database = new TestDatabase();
        var aldric = DemoCharacters.Aldric();
        using (var context = database.CreateContext())
        {
            context.Characters.Add(aldric);
            context.SaveChanges();
        }

        using (var context = database.CreateContext())
        {
            context.Characters.Where(c => c.Id == aldric.Id).ExecuteDelete();
        }

        using var check = database.CreateContext();
        int leftovers = check.Database
            .SqlQueryRaw<int>("SELECT (SELECT COUNT(*) FROM Resources) + (SELECT COUNT(*) FROM Features) + " +
                              "(SELECT COUNT(*) FROM Defenses) + (SELECT COUNT(*) FROM SpellSlotLevels) AS Value")
            .Single();
        Assert.Equal(0, leftovers);
    }

    [Fact]
    public void CharactersSavedBeforeGear_KeepArmorItemsAndCoinsAfterMigration()
    {
        // До этой миграции класс брони лежал готовыми слагаемыми, снаряжение — списком строк, золото — одним числом.
        // Модель так писать уже не умеет, поэтому база откатывается на шаг назад и старые данные вносятся запросами.
        using var database = new TestDatabase();
        var demo = DemoCharacters.All(DateTime.UtcNow);
        var paladin = demo.Single(c => c.CharacterClass == "Паладин");
        var rogue = demo.Single(c => c.CharacterClass == "Плут");
        var barbarian = demo.Single(c => c.CharacterClass == "Варвар");
        var wizard = demo.Single(c => c.CharacterClass == "Волшебник");
        var berserk = demo.Single(c => c.CharacterClass == "Колдун");
        berserk.CharacterClass = "Берсерк";     // защита без доспехов у класса, которого миграция не знает

        using (var context = database.CreateContext())
        {
            context.Characters.AddRange(demo);
            context.SaveChanges();

            var migrator = context.GetService<IMigrator>();
            migrator.Migrate("AddPreparedSpells");

            void AddPart(Character owner, int position, string name, int value) => context.Database.ExecuteSqlInterpolated(
                $"INSERT INTO ArmorParts (Id, CharacterId, Name, Position, Value) VALUES ({Guid.NewGuid()}, {owner.Id}, {name}, {position}, {value})");

            AddPart(paladin, 0, "Кольчуга", 16);
            AddPart(paladin, 1, "Щит", 2);
            AddPart(rogue, 0, "Кожаный доспех", 11);
            AddPart(rogue, 1, "Ловкость", 3);
            AddPart(barbarian, 0, "Нагрудник", 14);
            AddPart(barbarian, 1, "Ловкость", 1);
            AddPart(berserk, 0, "Защита без доспехов", 10);
            AddPart(berserk, 1, "Ловкость", 2);
            AddPart(berserk, 2, "Телосложение", 2);

            string equipment = "[\"Священный символ\",\"Набор священника\",\"20 стрел\",\"Подкова на удачу\"]";
            context.Database.ExecuteSqlInterpolated($"UPDATE Characters SET Equipment = {equipment}, Gold = {17} WHERE Id = {paladin.Id}");
            context.Database.ExecuteSqlInterpolated($"UPDATE Characters SET Equipment = {"[]"}, Gold = {4} WHERE Id = {rogue.Id}");
            string stocked = "Метательное. В запасе: 6. Мастерство «Замедление»: скорость цели уменьшается на 10 фт.";
            context.Database.ExecuteSqlInterpolated(
                $"UPDATE Weapons SET Description = {stocked} WHERE CharacterId = {paladin.Id} AND Name = {"Метательное копьё"}");

            migrator.Migrate();
        }

        using var check = database.CreateContext();
        Character Load(Character saved) => check.Characters.Single(c => c.Id == saved.Id);

        var loadedPaladin = Load(paladin);
        Assert.Equal(18, loadedPaladin.ArmorClass);
        Assert.Equal(
            [("Кольчуга", ArmorKind.Body, 16, DexterityLimit.None, 55.0, true), ("Щит", ArmorKind.Shield, 2, DexterityLimit.None, 6.0, false)],
            loadedPaladin.Armor.OrderBy(a => a.Kind).Select(a => (a.Name, a.Kind, a.ArmorClass, a.Dexterity, a.Weight, a.HasStealthDisadvantage)));
        Assert.All(loadedPaladin.Armor, piece => Assert.True(piece.IsEquipped));
        Assert.Equal(17, loadedPaladin.Coins.Gold);
        Assert.Equal(0, loadedPaladin.Coins.Silver);

        var items = loadedPaladin.Items.ToDictionary(i => i.Name);
        Assert.Equal(["Набор священника", "Подкова на удачу", "Священный символ", "Стрелы"], items.Keys.Order());
        Assert.Equal((ItemCategory.Supplies, 20, 0.05), (items["Стрелы"].Category, items["Стрелы"].Quantity, items["Стрелы"].Weight));
        Assert.Equal((ItemCategory.Trinket, true), (items["Священный символ"].Category, items["Священный символ"].IsEquipped));
        Assert.Equal((ItemCategory.Gear, 29.0, false), (items["Набор священника"].Category, items["Набор священника"].Weight, items["Набор священника"].IsEquipped));
        Assert.Equal((ItemCategory.Gear, 0.0, 1), (items["Подкова на удачу"].Category, items["Подкова на удачу"].Weight, items["Подкова на удачу"].Quantity));
        Assert.Equal(4, loadedPaladin.Items.Select(i => i.Id).Distinct().Count());

        var javelin = loadedPaladin.Weapons.Single(w => w.Name == "Метательное копьё");
        Assert.Equal(6, javelin.Quantity);
        Assert.Equal("Метательное. Мастерство «Замедление»: скорость цели уменьшается на 10 фт.", javelin.Description);
        Assert.Equal(2, javelin.Weight);
        var longsword = loadedPaladin.Weapons.Single(w => w.Name == "Длинный меч");
        Assert.Equal((1, 3.0, true), (longsword.Quantity, longsword.Weight, longsword.IsEquipped));
        Assert.Equal(2, loadedPaladin.WieldedWeapons().Count());

        var loadedRogue = Load(rogue);
        Assert.Equal(DexterityLimit.Full, loadedRogue.Armor.Single().Dexterity);
        Assert.Equal(14, loadedRogue.ArmorClass);       // кожаный 11 + Ловкость 17 (+3), теперь уже из характеристики
        Assert.Equal(4, loadedRogue.Coins.Gold);
        Assert.Empty(loadedRogue.Items);

        var loadedBarbarian = Load(barbarian);
        Assert.Equal(AbilityType.Constitution, loadedBarbarian.UnarmoredDefenseAbility);    // по классу: в доспехе слагаемого не было
        Assert.Equal(DexterityLimit.UpToTwo, loadedBarbarian.Armor.Single().Dexterity);
        Assert.Equal(15, loadedBarbarian.ArmorClass);

        var loadedBerserk = Load(berserk);
        Assert.Equal(AbilityType.Constitution, loadedBerserk.UnarmoredDefenseAbility);      // по слагаемому «Телосложение»
        Assert.Empty(loadedBerserk.Armor);
        Assert.Equal(14, loadedBerserk.ArmorClass);     // 10 + Ловкость 14 (+2) + Телосложение 14 (+2)

        var loadedWizard = Load(wizard);
        Assert.Null(loadedWizard.UnarmoredDefenseAbility);
        Assert.Empty(loadedWizard.Armor);
        Assert.Empty(loadedWizard.Items);               // пустой столбец снаряжения миграцию не ломает
        Assert.Equal(12, loadedWizard.ArmorClass);

        Assert.All(demo, saved => Assert.Empty(Load(saved).Validate()));
    }

    [Fact]
    public void DungeoneersPackSavedWithOldWeight_GetsWeightFromSrd()
    {
        // Откат на шаг назад и повтор миграции воспроизводят базу, где набор записан с прежним весом 65 фунтов.
        const string pack = "Набор исследователя подземелий";
        using var database = new TestDatabase();
        var aldric = DemoCharacters.Aldric();
        aldric.Items =
        [
            new() { Name = pack, Category = ItemCategory.Gear, Weight = 65 },
            new() { Name = pack, Category = ItemCategory.Gear, Weight = 40 },      // вес уже поправлен игроком
            new() { Name = "Сундук с книгами", Category = ItemCategory.Gear, Weight = 65 },
        ];
        using (var context = database.CreateContext())
        {
            context.Characters.Add(aldric);
            context.SaveChanges();

            var migrator = context.GetService<IMigrator>();
            migrator.Migrate("AddJournal");
            migrator.Migrate();
        }

        using var check = database.CreateContext();
        Assert.Equal(
            [(pack, 40.0), (pack, 55.0), ("Сундук с книгами", 65.0)],
            check.Characters.Single().Items.Select(item => (item.Name, item.Weight)).Order());
    }
}
