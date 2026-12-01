using System.Text.RegularExpressions;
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

    // --- Поля карточки по-русски. Справочник хранит их английским текстом, по нему же их читает домен. ---

    private static readonly (string Key, string Name)[] SchoolNames =
    [
        ("Abjuration", "Ограждение"), ("Conjuration", "Вызов"), ("Divination", "Прорицание"), ("Enchantment", "Очарование"),
        ("Evocation", "Воплощение"), ("Illusion", "Иллюзия"), ("Necromancy", "Некромантия"), ("Transmutation", "Преобразование"),
    ];

    private static readonly string[] ScalingHeadings = ["Using a Higher-Level Spell Slot.", "Cantrip Upgrade."];

    private static readonly Regex SpanPattern = new(@"^(\d+)\s*(round|minute|hour|day)s?$", RegexOptions.IgnoreCase);

    /// <summary>Школы магии: ключ, как в справочнике, и русское название.</summary>
    public static IReadOnlyList<(string Key, string Name)> Schools => SchoolNames;

    public static bool IsTranslated(Spell spell) => Translated.ContainsKey(spell.Id);

    public static string School(Spell spell)
    {
        string key = spell.School.Trim();
        var known = SchoolNames.FirstOrDefault(school => school.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        return known.Name ?? key;
    }

    public static string LevelCaption(int level) => level == 0 ? "Заговоры" : $"{level} ур";

    /// <summary>Время накладывания коротко: Действие, Бонус, Реакция, 10 мин.</summary>
    public static string Time(Spell spell) => spell.CastingAction switch
    {
        ActionKind.Action => "Действие",
        ActionKind.BonusAction => "Бонус",
        ActionKind.Reaction => "Реакция",
        _ => Span(spell.CastingTime.Trim()) ?? spell.CastingTime.Trim(),
    };

    /// <summary>Условие реакции или бонусного действия, английским текстом справочника; null — условия нет.</summary>
    public static string? TimeCondition(Spell spell)
    {
        int comma = spell.CastingTime.IndexOf(',');
        return spell.CastingAction is not null && comma >= 0 ? spell.CastingTime[(comma + 1)..].Trim() : null;
    }

    public static string Range(Spell spell) =>
        string.IsNullOrWhiteSpace(spell.Range) ? "—" : Capitalize(Format.SpellRange(spell.Range));

    /// <summary>Компоненты русскими буквами и материал отдельно: его описание в справочнике английское.</summary>
    public static (string Letters, string? Material) Components(Spell spell)
    {
        string text = spell.Components.Trim();
        int open = text.IndexOf('(');
        var letters = (open >= 0 ? text[..open] : text)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(letter => letter.ToUpperInvariant() switch { "V" => "В", "S" => "С", "M" => "М", _ => letter });
        string? material = open >= 0 ? text[(open + 1)..].TrimEnd(')', ' ') : null;

        string joined = string.Join(", ", letters);
        return (joined == "" ? "—" : joined, string.IsNullOrWhiteSpace(material) ? null : material);
    }

    public static string Duration(Spell spell)
    {
        string text = spell.Duration.Trim();

        // Концентрация в справочнике записана и отдельным признаком, и иногда словом в самой длительности.
        if (text.StartsWith("Concentration", StringComparison.OrdinalIgnoreCase))
        {
            text = text["Concentration".Length..].TrimStart(',', ' ');
        }
        bool isLimit = text.StartsWith("up to ", StringComparison.OrdinalIgnoreCase);
        if (isLimit) text = text[6..].Trim();

        string length = text.ToLowerInvariant() switch
        {
            "" => "—",
            "instantaneous" => "мгновенно",
            "until dispelled" => "пока не рассеют",
            "until dispelled or triggered" => "пока не рассеют или не сработает",
            "special" => "особая",
            _ => Span(text) ?? text,
        };
        if (isLimit) length = "до " + length;

        return spell.RequiresConcentration ? $"Концентрация, {length}" : Capitalize(length);
    }

    /// <summary>
    /// Текст заклинания и отдельно абзац об усилении ячейкой или уровнем: в справочнике он идёт
    /// последним абзацем описания. У переведённых заклинаний усиление уже внутри русского текста.
    /// </summary>
    public static (string Text, string? Scaling) Description(Spell spell)
    {
        if (For(spell).Description is { } translated) return (translated, null);

        foreach (var heading in ScalingHeadings)
        {
            int start = spell.Description.IndexOf(heading, StringComparison.Ordinal);
            if (start >= 0)
            {
                return (spell.Description[..start].TrimEnd(), spell.Description[(start + heading.Length)..].Trim());
            }
        }
        return (spell.Description.Trim(), null);
    }

    /// <summary>Откуда карточка и на каком языке её текст.</summary>
    public static string SourceLabel(Spell spell) =>
        spell.Source == SpellSource.Custom ? "Своё"
        : IsTranslated(spell) ? $"SRD 5.2 · {spell.Name}"
        : "SRD 5.2 · EN";

    private static string? Span(string text)
    {
        var match = SpanPattern.Match(text);
        if (!match.Success) return null;

        int count = int.Parse(match.Groups[1].Value);
        string unit = match.Groups[2].Value.ToLowerInvariant() switch
        {
            "round" => Format.Plural(count, "раунд", "раунда", "раундов"),
            "minute" => "мин",
            "hour" => "ч",
            _ => Format.Plural(count, "день", "дня", "дней"),
        };
        return $"{count} {unit}";
    }

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpper(text[0]) + text[1..];
}
