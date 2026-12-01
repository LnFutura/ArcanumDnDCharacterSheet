using Arcanum.Domain;

namespace Arcanum.Client.Components;

/// <summary>Подписи, которые показывают, из чего сложено число. Сами числа считает домен.</summary>
public static class StatTexts
{
    public static string Ability(Character character, AbilityType ability)
    {
        var score = character.Abilities.Get(ability);
        var modifier = Format.Signed(score.Modifier);
        var rounding = score.Score % 2 == 0 ? "" : ", округление вниз";

        var parts = new List<string> { $"модификатор {modifier}" };
        if (score.IsSaveProficient)
        {
            parts.Add($"мастерство {Format.Signed(character.ProficiencyBonus)}");
        }
        if (character.SaveBonusAbility is AbilityType source)
        {
            parts.Add($"бонус {Format.FullNameGenitive(source)} {Format.Signed(character.SaveBonus)}");
        }

        return $"{Format.FullName(ability)} {score.Score}: модификатор {modifier} = ({score.Score} − 10) / 2{rounding}\n" +
               $"Спасбросок {Format.Signed(character.SavingThrow(ability))} = {string.Join(" + ", parts)}";
    }

    /// <summary>Из чего сложен бонус навыка: «Сила +3, мастерство +3».</summary>
    public static string Skill(Character character, Skill skill)
    {
        var ability = skill.Ability();
        var parts = new List<string> { $"{Format.FullName(ability)} {Format.Signed(character.Abilities.Get(ability).Modifier)}" };
        if (character.IsProficient(skill))
        {
            parts.Add($"мастерство {Format.Signed(character.ProficiencyBonus)}");
        }
        if (character.HasExpertise(skill))
        {
            parts.Add($"компетентность {Format.Signed(character.ProficiencyBonus)}");
        }
        return string.Join(", ", parts);
    }

    /// <summary>Когда возвращается запас: подпись и вид отметки (short — короткий отдых, long — долгий).</summary>
    public static (string Text, string Kind)[] Recharge(RechargeType recharge) => recharge switch
    {
        RechargeType.ShortRest => [("короткий отдых", "short")],
        RechargeType.OneOnShortRest => [("1 на коротком", "short"), ("все на долгом", "long")],
        RechargeType.LongRest => [("долгий отдых", "long")],
        _ => throw new ArgumentOutOfRangeException(nameof(recharge), recharge, null),
    };
}
