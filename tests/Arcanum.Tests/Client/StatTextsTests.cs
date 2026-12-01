using Arcanum.Client.Components;
using Arcanum.Domain;

namespace Arcanum.Tests.Client;

public class StatTextsTests
{
    [Fact]
    public void Ability_ShowsWhatTheNumbersAreMadeOf()
    {
        var text = StatTexts.Ability(DemoCharacters.Aldric(), AbilityType.Strength);

        Assert.Equal("Сила 16: модификатор +3 = (16 − 10) / 2\nСпасбросок +6 = модификатор +3 + бонус Харизмы +3", text);
    }

    [Fact]
    public void Ability_IncludesProficiencyWhenSaveIsProficient()
    {
        var text = StatTexts.Ability(DemoCharacters.Aldric(), AbilityType.Charisma);

        Assert.EndsWith("Спасбросок +9 = модификатор +3 + мастерство +3 + бонус Харизмы +3", text);
    }

    [Fact]
    public void Ability_ShowsNegativeModifier()
    {
        var text = StatTexts.Ability(DemoCharacters.Aldric(), AbilityType.Intelligence);

        Assert.Equal("Интеллект 8: модификатор −1 = (8 − 10) / 2\nСпасбросок +2 = модификатор −1 + бонус Харизмы +3", text);
    }

    [Fact]
    public void Ability_MentionsRoundingForOddScores()
    {
        var character = new Character { Abilities = new Abilities { Dexterity = new() { Score = 15 } } };

        var text = StatTexts.Ability(character, AbilityType.Dexterity);

        Assert.Equal("Ловкость 15: модификатор +2 = (15 − 10) / 2, округление вниз\nСпасбросок +2 = модификатор +2", text);
    }

    [Fact]
    public void Skill_ShowsWhatTheBonusIsMadeOf()
    {
        var aldric = DemoCharacters.Aldric();   // 6 уровень: мастерство +3
        aldric.SkillProficiencies = [Skill.Athletics, Skill.Persuasion];
        aldric.SkillExpertise = [Skill.Persuasion];

        Assert.Equal("Сила +3, мастерство +3", StatTexts.Skill(aldric, Skill.Athletics));
        Assert.Equal("Харизма +3, мастерство +3, компетентность +3", StatTexts.Skill(aldric, Skill.Persuasion));
        Assert.Equal("Интеллект −1", StatTexts.Skill(aldric, Skill.Arcana));
        Assert.Equal(9, aldric.SkillBonus(Skill.Persuasion));
    }

    [Fact]
    public void Recharge_SaysWhenTheSupplyComesBack()
    {
        Assert.Equal([("короткий отдых", "short")], StatTexts.Recharge(RechargeType.ShortRest));
        Assert.Equal([("1 на коротком", "short"), ("все на долгом", "long")], StatTexts.Recharge(RechargeType.OneOnShortRest));
        Assert.Equal([("долгий отдых", "long")], StatTexts.Recharge(RechargeType.LongRest));
    }

    [Fact]
    public void AbilityCodes_AreLatinAsInRulebooks()
    {
        Assert.Equal("STR DEX CON INT WIS CHA", string.Join(" ", Enum.GetValues<AbilityType>().Select(Format.Code)));
    }
}
