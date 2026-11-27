using Arcanum.Domain;
using Arcanum.Domain.Creation;

namespace Arcanum.Client.Components;

/// <summary>Подписи мастера создания персонажа. Что выбрано и чего не хватает, решает CharacterDraft.</summary>
public static class CreateTexts
{
    public static readonly CreationStep[] Steps = Enum.GetValues<CreationStep>();
    public static readonly AbilityType[] Abilities = Enum.GetValues<AbilityType>();

    public static string StepTitle(CreationStep step) => step switch
    {
        CreationStep.Class => "Класс",
        CreationStep.Background => "Предыстория",
        CreationStep.Species => "Вид и языки",
        CreationStep.Abilities => "Характеристики",
        CreationStep.ClassChoices => "Выборы класса",
        CreationStep.Equipment => "Снаряжение",
        CreationStep.Details => "Детали",
        CreationStep.Summary => "Итог",
        _ => throw new ArgumentOutOfRangeException(nameof(step), step, null),
    };

    public static string MethodTitle(AbilityMethod method) => method switch
    {
        AbilityMethod.StandardArray => "Стандартный",
        AbilityMethod.Rolled => "Броски",
        AbilityMethod.PointBuy => "Покупка",
        _ => throw new ArgumentOutOfRangeException(nameof(method), method, null),
    };

    public static string AbilityList(IEnumerable<AbilityType> abilities) =>
        string.Join(" · ", abilities.Select(Format.ShortName));

    public static string AbilityNames(IEnumerable<AbilityType> abilities) =>
        string.Join(", ", abilities.Select(Format.FullName));

    public static string SkillList(IEnumerable<Skill> skills) =>
        string.Join(", ", skills.Select(Format.SkillName));

    public static string Lineage(LineageOption lineage) =>
        lineage.Hint is null ? lineage.Name : $"{lineage.Name} · {lineage.Hint}";

    public static string Spells(ClassOption cls) =>
        (cls.Cantrips > 0 ? $"заговоров {cls.Cantrips} · " : "") + $"подготовлено {cls.PreparedSpells}";

    /// <summary>Подпись набора: буква нужна, только когда наборов несколько, как у воина.</summary>
    public static string KitTitle(ClassOption cls, int index) =>
        cls.Kits.Length > 1 ? $"Стартовый набор {(char)('А' + index)}" : "Стартовый набор";

    public static string Subtitle(CharacterDraft draft, bool withLineage = false)
    {
        string? species = draft.Species is not { } chosen ? null
            : withLineage && draft.Lineage is { } lineage ? $"{chosen.Name} ({lineage.Name.ToLowerInvariant()})"
            : chosen.Name;
        string? cls = draft.Class is { } c ? $"{c.Name} 1" : null;

        return string.Join(" · ", new[] { species, cls, draft.Background?.Name }.Where(part => !string.IsNullOrWhiteSpace(part)));
    }
}
