using Arcanum.Domain;

namespace Arcanum.Client.Components;

/// <summary>Как заклинание подписано на экране.</summary>
/// <param name="Name">Название.</param>
/// <param name="Icon">Значок в списке действий и на полоске эффектов.</param>
/// <param name="Summary">Строка под названием; null — собирается из уровня и дистанции.</param>
/// <param name="Description">Описание; null — английский текст справочника.</param>
/// <param name="Effect">Описание на полоске эффектов; null — как обычное описание.</param>
/// <param name="ForSlot">Что меняет уровень ячейки.</param>
public sealed record SpellText(
    string Name,
    string Icon,
    string? Summary = null,
    string? Description = null,
    string? Effect = null,
    Func<int, string>? ForSlot = null);

/// <summary>
/// Русские подписи заклинаний. В справочнике SRD тексты только на английском, поэтому здесь
/// переведены лишь заклинания демо-персонажа; остальные показываются как в справочнике.
/// </summary>
public static class SpellTexts
{
    private static readonly Dictionary<Guid, SpellText> Translated = new()
    {
        [Spell.SrdId("bless")] = new(
            "Благословение", "✦",
            Summary: "1 ур · до 3 существ · 30 фт",
            Description: "Цели добавляют к4 к броскам атаки и спасброскам. Концентрация, до 1 минуты. За каждый уровень слота выше 1-го — ещё одна цель.",
            Effect: "Благословение (концентрация): +к4 к броскам атаки и спасброскам.",
            ForSlot: level => $"Целей: {2 + Math.Max(1, level)}"),
        [Spell.SrdId("divine-smite")] = new(
            "Божественная кара", "✸",
            Summary: "после попадания · 2к8 излучением",
            Description: "Сразу после попадания оружием ближнего боя или безоружным ударом цель получает дополнительный урон излучением: 2к8, +1к8 за каждый уровень слота выше 1-го и ещё +1к8 против исчадий и нежити.",
            ForSlot: level => $"Урон: {Math.Max(1, level) + 1}к8 излучением"),
        [Spell.SrdId("shield-of-faith")] = new(
            "Щит веры", "◈",
            Summary: "1 ур · +2 к КБ · 60 фт",
            Description: "Существо по вашему выбору в пределах 60 фт получает +2 к КБ. Концентрация, до 10 минут.",
            Effect: "Щит веры (концентрация): +2 к КБ."),
        [Spell.SrdId("cure-wounds")] = new(
            "Лечение ран", "✚",
            Description: "Существо, которого вы касаетесь, восстанавливает 2к8 + модификатор заклинательной характеристики хитов. За каждый уровень слота выше 1-го лечение растёт на 2к8."),
        [Spell.SrdId("lesser-restoration")] = new(
            "Малое восстановление", "✚",
            Description: "Вы касаетесь существа и снимаете с него одно состояние: «Ослеплён», «Оглушён», «Парализован» или «Отравлен»."),
        [Spell.SrdId("aid")] = new(
            "Подмога", "✦",
            Description: "До трёх существ в пределах 30 фт: максимум и текущие хиты каждой цели растут на 5 на 8 часов. За каждый уровень слота выше 2-го ещё +5."),
    };

    public static SpellText For(Spell spell) =>
        Translated.GetValueOrDefault(spell.Id) ?? new SpellText(spell.Name, "✦");

    public static string Summary(Spell spell)
    {
        var text = For(spell);
        if (text.Summary is not null) return text.Summary;

        var level = spell.IsCantrip ? "заговор" : $"{spell.Level} ур";
        return string.IsNullOrWhiteSpace(spell.Range) ? level : $"{level} · {Format.SpellRange(spell.Range)}";
    }
}
