using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class CharacterRulesTests
{
    [Theory]
    [InlineData(1, 2)]
    [InlineData(4, 2)]
    [InlineData(5, 3)]
    [InlineData(8, 3)]
    [InlineData(9, 4)]
    [InlineData(13, 5)]
    [InlineData(17, 6)]
    [InlineData(20, 6)]
    public void ProficiencyBonus_DependsOnLevel(int level, int expected)
    {
        var character = new Character { Level = level };
        Assert.Equal(expected, character.ProficiencyBonus);
    }

    [Theory]
    [InlineData(AbilityType.Charisma, 6)]   // мод +3 и мастерство +3
    [InlineData(AbilityType.Wisdom, 4)]     // мод +1 и мастерство +3
    [InlineData(AbilityType.Strength, 4)]   // мод +4 без мастерства
    [InlineData(AbilityType.Dexterity, 0)]  // мод 0 без мастерства
    public void SavingThrow_AddsProficiencyOnlyWhenProficient(AbilityType ability, int expected)
    {
        Assert.Equal(expected, TestCharacters.Paladin().SavingThrow(ability));
    }

    [Fact]
    public void Initiative_IsDexterityModifier()
    {
        Assert.Equal(0, TestCharacters.Paladin().Initiative);
    }

    [Fact]
    public void SpellNumbers_ForPaladin()
    {
        var paladin = TestCharacters.Paladin();
        Assert.Equal(14, paladin.SpellSaveDc);       // 8 + 3 + 3
        Assert.Equal(6, paladin.SpellAttackBonus);   // 3 + 3
    }

    [Fact]
    public void SpellNumbers_NullForNonCaster()
    {
        var fighter = TestCharacters.Paladin();
        fighter.Spellcasting = null;
        Assert.Null(fighter.SpellSaveDc);
        Assert.Null(fighter.SpellAttackBonus);
    }
}
