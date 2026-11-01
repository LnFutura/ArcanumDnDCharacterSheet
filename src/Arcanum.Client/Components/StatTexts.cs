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
}
