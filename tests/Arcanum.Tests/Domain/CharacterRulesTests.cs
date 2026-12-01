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

    [Theory]
    [InlineData(Skill.Athletics, true, 7)]       // Сила +4 и мастерство +3
    [InlineData(Skill.Athletics, false, 4)]
    [InlineData(Skill.Persuasion, true, 6)]      // Харизма +3 и мастерство +3
    [InlineData(Skill.Arcana, false, -1)]        // Интеллект 8
    [InlineData(Skill.Stealth, false, 0)]
    public void SkillBonus_AddsProficiencyOnlyWhenProficient(Skill skill, bool isProficient, int expected)
    {
        var paladin = TestCharacters.Paladin();
        if (isProficient) paladin.SkillProficiencies.Add(skill);

        Assert.Equal(isProficient, paladin.IsProficient(skill));
        Assert.Equal(expected, paladin.SkillBonus(skill));
    }

    [Fact]
    public void Expertise_DoublesProficiencyBonus()
    {
        // Паладин 5 уровня: мастерство +3, Харизма +3.
        var paladin = TestCharacters.Paladin();
        paladin.SkillProficiencies = [Skill.Persuasion];
        paladin.SkillExpertise = [Skill.Persuasion];

        Assert.True(paladin.HasExpertise(Skill.Persuasion));
        Assert.Equal(9, paladin.SkillBonus(Skill.Persuasion));     // +3 и мастерство дважды
        Assert.Empty(paladin.Validate());

        // Без владения компетентности нет: такая запись не проходит проверку и бонуса не даёт.
        paladin.SkillProficiencies.Clear();
        Assert.False(paladin.HasExpertise(Skill.Persuasion));
        Assert.Equal(3, paladin.SkillBonus(Skill.Persuasion));
        Assert.NotEmpty(paladin.Validate());
    }

    [Fact]
    public void Expertise_CountsInPassivePerception()
    {
        var scout = new Character { Level = 5, SkillProficiencies = [Skill.Perception], SkillExpertise = [Skill.Perception] };

        Assert.Equal(16, scout.PassivePerception);     // 10 + Мудрость 0 + 3 + 3
    }

    [Fact]
    public void EverySkill_HasAbility()
    {
        // Таблица навыков SRD 5.2.1: один на Силу, три на Ловкость, по пять на Интеллект и Мудрость, четыре на Харизму.
        var perAbility = Enum.GetValues<Skill>().GroupBy(skill => skill.Ability()).ToDictionary(g => g.Key, g => g.Count());

        Assert.Equal(18, Enum.GetValues<Skill>().Length);
        Assert.Equal(1, perAbility[AbilityType.Strength]);
        Assert.Equal(3, perAbility[AbilityType.Dexterity]);
        Assert.Equal(5, perAbility[AbilityType.Intelligence]);
        Assert.Equal(5, perAbility[AbilityType.Wisdom]);
        Assert.Equal(4, perAbility[AbilityType.Charisma]);
        Assert.False(perAbility.ContainsKey(AbilityType.Constitution));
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
