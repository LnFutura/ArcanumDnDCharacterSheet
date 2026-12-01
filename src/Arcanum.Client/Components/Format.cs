using System.Globalization;
using Arcanum.Domain;

namespace Arcanum.Client.Components;

/// <summary>Как числа и названия из домена выглядят на экране.</summary>
public static class Format
{
    public static string Signed(int value) => value >= 0 ? $"+{value}" : $"−{-value}";

    public static string ShortName(AbilityType ability) => ability switch
    {
        AbilityType.Strength => "Сил",
        AbilityType.Dexterity => "Лов",
        AbilityType.Constitution => "Тел",
        AbilityType.Intelligence => "Инт",
        AbilityType.Wisdom => "Мдр",
        AbilityType.Charisma => "Хар",
        _ => throw new ArgumentOutOfRangeException(nameof(ability), ability, null),
    };

    /// <summary>Латинское сокращение, как в книгах правил: им подписаны медальоны и группы навыков на «Статах».</summary>
    public static string Code(AbilityType ability) => ability switch
    {
        AbilityType.Strength => "STR",
        AbilityType.Dexterity => "DEX",
        AbilityType.Constitution => "CON",
        AbilityType.Intelligence => "INT",
        AbilityType.Wisdom => "WIS",
        AbilityType.Charisma => "CHA",
        _ => throw new ArgumentOutOfRangeException(nameof(ability), ability, null),
    };

    public static string FullName(AbilityType ability) => ability switch
    {
        AbilityType.Strength => "Сила",
        AbilityType.Dexterity => "Ловкость",
        AbilityType.Constitution => "Телосложение",
        AbilityType.Intelligence => "Интеллект",
        AbilityType.Wisdom => "Мудрость",
        AbilityType.Charisma => "Харизма",
        _ => throw new ArgumentOutOfRangeException(nameof(ability), ability, null),
    };

    public static string FullNameGenitive(AbilityType ability) => ability switch
    {
        AbilityType.Strength => "Силы",
        AbilityType.Dexterity => "Ловкости",
        AbilityType.Constitution => "Телосложения",
        AbilityType.Intelligence => "Интеллекта",
        AbilityType.Wisdom => "Мудрости",
        AbilityType.Charisma => "Харизмы",
        _ => throw new ArgumentOutOfRangeException(nameof(ability), ability, null),
    };

    public static string SkillName(Skill skill) => skill switch
    {
        Skill.Acrobatics => "Акробатика",
        Skill.AnimalHandling => "Уход за животными",
        Skill.Arcana => "Магия",
        Skill.Athletics => "Атлетика",
        Skill.Deception => "Обман",
        Skill.History => "История",
        Skill.Insight => "Проницательность",
        Skill.Intimidation => "Запугивание",
        Skill.Investigation => "Анализ",
        Skill.Medicine => "Медицина",
        Skill.Nature => "Природа",
        Skill.Perception => "Внимательность",
        Skill.Performance => "Выступление",
        Skill.Persuasion => "Убеждение",
        Skill.Religion => "Религия",
        Skill.SleightOfHand => "Ловкость рук",
        Skill.Stealth => "Скрытность",
        Skill.Survival => "Выживание",
        _ => throw new ArgumentOutOfRangeException(nameof(skill), skill, null),
    };

    public static string DamageName(DamageType type) => type switch
    {
        DamageType.Acid => "Кислота",
        DamageType.Bludgeoning => "Дробящий",
        DamageType.Cold => "Холод",
        DamageType.Fire => "Огонь",
        DamageType.Force => "Силовое поле",
        DamageType.Lightning => "Электричество",
        DamageType.Necrotic => "Некротический",
        DamageType.Piercing => "Колющий",
        DamageType.Poison => "Яд",
        DamageType.Psychic => "Психический",
        DamageType.Radiant => "Излучение",
        DamageType.Slashing => "Рубящий",
        DamageType.Thunder => "Звук",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    // U+FE0E просит у телефона текстовый знак: иначе вместо значка в цвете темы он рисует цветной эмодзи.
    public static string DamageIcon(DamageType type) => type switch
    {
        DamageType.Acid => "◒",
        DamageType.Bludgeoning => "●",
        DamageType.Cold => "❄︎",
        DamageType.Fire => "△",
        DamageType.Force => "✧",
        DamageType.Lightning => "ϟ",
        DamageType.Necrotic => "☠︎",
        DamageType.Piercing => "➹",
        DamageType.Poison => "⚗︎",
        DamageType.Psychic => "◎",
        DamageType.Radiant => "☼",
        DamageType.Slashing => "⚔︎",
        DamageType.Thunder => "≋",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    public static string DamageIconClass(DamageType type) => type switch
    {
        DamageType.Fire => "fire",
        DamageType.Poison => "poison",
        DamageType.Cold => "cold",
        _ => "other",
    };

    public static string RelationLabel(DamageRelation relation) => relation switch
    {
        DamageRelation.Resist => "сопр.",
        DamageRelation.Immune => "иммун.",
        DamageRelation.Vulnerable => "уязв.",
        _ => throw new ArgumentOutOfRangeException(nameof(relation), relation, null),
    };

    public static string RelationClass(DamageRelation relation) => relation switch
    {
        DamageRelation.Resist => "res",
        DamageRelation.Immune => "imm",
        DamageRelation.Vulnerable => "vuln",
        _ => throw new ArgumentOutOfRangeException(nameof(relation), relation, null),
    };

    public static string RelationEffect(DamageRelation relation) => relation switch
    {
        DamageRelation.Resist => "сопротивление — вдвое меньше",
        DamageRelation.Immune => "иммунитет — урона нет",
        DamageRelation.Vulnerable => "уязвимость — вдвое больше",
        _ => throw new ArgumentOutOfRangeException(nameof(relation), relation, null),
    };

    public static string DefenseDescription(Defense defense) =>
        $"{DamageName(defense.DamageType)} — {RelationEffect(defense.Relation)}.";

    /// <summary>Когда играли в последний раз; null — неизвестно, персонажа ещё не меняли.</summary>
    public static string? LastPlayed(DateTime updatedAt, DateTime now)
    {
        if (updatedAt == default) return null;
        if (now - updatedAt < TimeSpan.FromMinutes(5)) return "только что";

        int days = (now.Date - updatedAt.Date).Days;
        return days switch
        {
            <= 0 => "сегодня",
            1 => "вчера",
            < 7 => $"{days} {Plural(days, "день", "дня", "дней")} назад",
            < 14 => "неделю назад",
            < 30 => $"{days / 7} {Plural(days / 7, "неделю", "недели", "недель")} назад",
            < 60 => "месяц назад",
            < 365 => $"{days / 30} {Plural(days / 30, "месяц", "месяца", "месяцев")} назад",
            _ => "больше года назад",
        };
    }

    /// <summary>Форма слова при числе: 1 раунд, 2 раунда, 5 раундов.</summary>
    public static string Plural(int number, string one, string few, string many)
    {
        int lastTwo = number % 100, last = number % 10;
        if (lastTwo is >= 11 and <= 14) return many;
        return last switch
        {
            1 => one,
            >= 2 and <= 4 => few,
            _ => many,
        };
    }

    /// <summary>Кости в русской записи: 1d8 становится 1к8.</summary>
    public static string Dice(string dice) => dice.Replace('d', 'к');

    public static string SpellRange(string range)
    {
        // В нескольких записях справочника к дистанции прилип хвост «Component: V, S».
        int tail = range.IndexOf(" Component", StringComparison.OrdinalIgnoreCase);
        string text = (tail >= 0 ? range[..tail] : range).Trim();

        return text.ToLowerInvariant() switch
        {
            "touch" => "касание",
            "self" => "на себя",
            "sight" => "в пределах видимости",
            "unlimited" => "без ограничений",
            "special" => "особая",
            "1 mile" => "1 миля",
            _ when text.EndsWith(" feet", StringComparison.OrdinalIgnoreCase) => text[..^5] + " фт",
            _ when text.EndsWith(" miles", StringComparison.OrdinalIgnoreCase) => text[..^6] + " миль",
            _ => text,
        };
    }

    /// <summary>Название под значком: длинное сокращается, в подпись влезает примерно девять букв.</summary>
    public static string ShortLabel(string name) => name.Length <= 9 ? name : name[..7] + ".";

    // Числа для SVG всегда с точкой: при русской настройке браузера запятая сломала бы атрибут.
    public static string SvgNumber(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
