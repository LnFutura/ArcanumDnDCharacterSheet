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

    /// <summary>Кости в русской записи: 1d8 становится 1к8.</summary>
    public static string Dice(string dice) => dice.Replace('d', 'к');

    public static string SpellRange(string range) => range switch
    {
        "Touch" => "касание",
        "Self" => "на себя",
        _ when range.EndsWith(" feet", StringComparison.OrdinalIgnoreCase) => range[..^5] + " фт",
        _ => range,
    };

    /// <summary>Название под значком: длинное сокращается, в подпись влезает примерно девять букв.</summary>
    public static string ShortLabel(string name) => name.Length <= 9 ? name : name[..7] + ".";

    // Числа для SVG всегда с точкой: при русской настройке браузера запятая сломала бы атрибут.
    public static string SvgNumber(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
