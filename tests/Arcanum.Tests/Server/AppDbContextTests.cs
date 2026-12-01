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
        original.Gold = 9;
        original.SkillProficiencies = [Skill.Athletics, Skill.SleightOfHand];
        original.SkillExpertise = [Skill.SleightOfHand];
        original.ToolProficiencies = ["Игровой набор"];
        original.Languages = ["Общий", "Драконий"];
        original.WeaponMasteries = ["Длинный меч", "Метательное копьё"];
        original.Equipment = ["Набор священника", "Священный символ"];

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
            Assert.Equal(9, loaded.Gold);
            Assert.Equal([Skill.Athletics, Skill.SleightOfHand], loaded.SkillProficiencies);
            Assert.Equal([Skill.SleightOfHand], loaded.SkillExpertise);
            Assert.Equal(["Игровой набор"], loaded.ToolProficiencies);
            Assert.Equal(["Общий", "Драконий"], loaded.Languages);
            Assert.Equal(["Длинный меч", "Метательное копьё"], loaded.WeaponMasteries);
            Assert.Equal(["Набор священника", "Священный символ"], loaded.Equipment);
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
}
