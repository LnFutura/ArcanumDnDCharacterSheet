namespace Arcanum.Domain.Creation;

/// <summary>
/// Своя предыстория по правилам SRD 5.2.1 «Создание предыстории»: три характеристики, черта
/// происхождения, два навыка, инструмент и 50 зм. Так вводятся и предыстории из книг, которых нет в SRD.
/// </summary>
public class CustomBackground
{
    public const int AbilityCount = 3;
    public const int SkillCount = 2;

    public string Name { get; set; } = "";
    public List<AbilityType> Abilities { get; set; } = [];
    public List<Skill> Skills { get; set; } = [];
    public string Feat { get; set; } = "";
    public string Tool { get; set; } = "";

    /// <summary>Чего не хватает, со строчной буквы для подписи «Нужно: …»; null — заполнена.</summary>
    public string? Missing() =>
        string.IsNullOrWhiteSpace(Name) ? "назовите предысторию"
        : Abilities.Count < AbilityCount ? $"характеристики предыстории: выберите ещё {AbilityCount - Abilities.Count}"
        : Skills.Count < SkillCount ? $"навыки предыстории: выберите ещё {SkillCount - Skills.Count}"
        : string.IsNullOrWhiteSpace(Feat) ? "выберите черту происхождения"
        : null;

    public BackgroundOption ToOption() => new()
    {
        Id = CharacterDraft.CustomBackgroundId,
        Name = Name.Trim(),
        Abilities = [.. Abilities],
        Feat = Feat.Trim(),
        Skills = [.. Skills],
        Tool = Tool.Trim(),
    };
}
