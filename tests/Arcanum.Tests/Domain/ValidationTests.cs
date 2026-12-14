using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class ValidationTests
{
    [Fact]
    public void TestPaladin_IsValid()
    {
        Assert.Empty(TestCharacters.Paladin().Validate());
    }

    [Fact]
    public void DemoAldric_IsValid()
    {
        Assert.Empty(DemoCharacters.Aldric().Validate());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void Level_OutsideOneToTwenty_IsInvalid(int level)
    {
        var character = TestCharacters.Paladin();
        character.Level = level;
        Assert.NotEmpty(character.Validate());
    }

    [Fact]
    public void SameSkillTwice_IsInvalid()
    {
        var character = TestCharacters.Paladin();
        character.SkillProficiencies = [Skill.Athletics, Skill.Religion, Skill.Athletics];
        Assert.NotEmpty(character.Validate());
    }

    [Fact]
    public void NegativeCoins_AreInvalid()
    {
        var character = TestCharacters.Paladin();
        character.Coins.Silver = -1;
        Assert.NotEmpty(character.Validate());
    }

    [Fact]
    public void BlankLineInLists_IsInvalid()
    {
        var character = TestCharacters.Paladin();
        character.Languages = ["Общий", " "];
        Assert.NotEmpty(character.Validate());
    }

    [Fact]
    public void FilledOriginFields_AreValid()
    {
        var character = TestCharacters.Paladin();
        character.Background = "Солдат";
        character.Lineage = "Красный дракон";
        character.SkillProficiencies = [Skill.Athletics, Skill.Intimidation];
        character.Languages = ["Общий", "Драконий"];
        character.Items = [new() { Name = "Набор священника", Weight = 29 }];
        character.Coins.Gold = 9;
        Assert.Empty(character.Validate());
    }

    [Fact]
    public void EmptyName_IsInvalid()
    {
        var character = TestCharacters.Paladin();
        character.Name = " ";
        Assert.NotEmpty(character.Validate());
    }

    [Fact]
    public void AbilityOutsideOneToThirty_IsInvalid()
    {
        var character = TestCharacters.Paladin();
        character.Abilities.Strength.Score = 31;
        Assert.NotEmpty(character.Validate());
    }

    [Fact]
    public void CurrentHpAboveMax_IsInvalid()
    {
        var character = TestCharacters.Paladin();
        character.HitPoints.Current = 50;
        Assert.NotEmpty(character.Validate());
    }

    [Fact]
    public void TwoDefensesForOneDamageType_AreInvalid()
    {
        var character = TestCharacters.Paladin();
        character.Defenses.Add(new() { DamageType = DamageType.Fire, Relation = DamageRelation.Immune });
        Assert.NotEmpty(character.Validate());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void SlotLevelOutsideOneToNine_IsInvalid(int level)
    {
        var character = TestCharacters.Paladin();
        character.Spellcasting!.SlotLevels.Add(new() { Level = level, Current = 1, Max = 1 });
        Assert.NotEmpty(character.Validate());
    }

    [Fact]
    public void ResourceAboveMax_IsInvalid()
    {
        var character = TestCharacters.Paladin();
        character.Resources[0].Current = 99;
        Assert.NotEmpty(character.Validate());
    }

    [Fact]
    public void ConcentrationOnUnknownSpell_IsInvalid()
    {
        var character = TestCharacters.Paladin();
        character.Concentration.Start(Guid.NewGuid());
        Assert.NotEmpty(character.Validate());
    }
}

public class SpellValidationTests
{
    private static Dictionary<Guid, Spell> Catalog() => new()
    {
        [TestCharacters.Bless] = TestCharacters.BlessSpell(),
        [TestCharacters.CureWounds] = TestCharacters.CureWoundsSpell(),
    };

    [Fact]
    public void KnownSpellsInCatalog_AreValid()
    {
        Assert.Empty(TestCharacters.Paladin().ValidateSpells(Catalog()));
    }

    [Fact]
    public void UnknownSpell_IsInvalid()
    {
        var paladin = TestCharacters.Paladin();
        paladin.Spellcasting!.KnownSpellIds.Add(Guid.NewGuid());
        Assert.NotEmpty(paladin.ValidateSpells(Catalog()));
    }

    [Fact]
    public void ConcentrationOnSpellWithoutConcentration_IsInvalid()
    {
        var paladin = TestCharacters.Paladin();
        paladin.Concentration.Start(TestCharacters.CureWounds);
        Assert.Contains(paladin.ValidateSpells(Catalog()), e => e.Contains("Cure Wounds"));
    }

    [Fact]
    public void ConcentrationOnConcentrationSpell_IsValid()
    {
        var paladin = TestCharacters.Paladin();
        paladin.Concentration.Start(TestCharacters.Bless);
        Assert.Empty(paladin.ValidateSpells(Catalog()));
    }
}
