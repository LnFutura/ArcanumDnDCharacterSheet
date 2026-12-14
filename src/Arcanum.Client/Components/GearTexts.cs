using System.Globalization;
using Arcanum.Domain;

namespace Arcanum.Client.Components;

public enum GearIconKind
{
    Armor,
    Shield,
    Melee,
    Ranged,
    Trinket,
    Potion,
    Supplies,
    Gear,
    Papers,
    Tools,
}

/// <summary>Как предметы из домена выглядят на экране «Снаряжение»: подписи, вес, значки.</summary>
public static class GearTexts
{
    /// <summary>Порядок групп в рюкзаке, как на макете; символы и украшения, которые сняли, идут последними.</summary>
    public static IReadOnlyList<ItemCategory> BackpackOrder { get; } =
    [
        ItemCategory.Potion, ItemCategory.Supplies, ItemCategory.Gear, ItemCategory.Papers, ItemCategory.Tools, ItemCategory.Trinket,
    ];

    public const string WeaponsAndArmorGroup = "Оружие и доспехи";

    public static string Group(ItemCategory category) => category switch
    {
        ItemCategory.Trinket => "Символы и украшения",
        ItemCategory.Potion => "Зелья",
        ItemCategory.Supplies => "Припасы",
        ItemCategory.Gear => "Снаряжение",
        ItemCategory.Papers => "Книги и бумаги",
        ItemCategory.Tools => "Инструменты",
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, null),
    };

    /// <summary>Название вида одной вещи: для выбора в форме.</summary>
    public static string Category(ItemCategory category) => category switch
    {
        ItemCategory.Trinket => "Символ, украшение",
        ItemCategory.Potion => "Зелье",
        ItemCategory.Supplies => "Припас",
        ItemCategory.Gear => "Снаряжение",
        ItemCategory.Papers => "Книга, бумага",
        ItemCategory.Tools => "Инструмент",
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, null),
    };

    public static string ArmorKindName(ArmorKind kind) => kind switch
    {
        ArmorKind.Body => "Доспех",
        ArmorKind.Shield => "Щит",
        ArmorKind.Bonus => "Прибавка к КБ",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    public static string Dexterity(DexterityLimit limit) => limit switch
    {
        DexterityLimit.Full => "Лёгкий: вся Ловкость",
        DexterityLimit.UpToTwo => "Средний: до +2",
        DexterityLimit.None => "Тяжёлый: без Ловкости",
        _ => throw new ArgumentOutOfRangeException(nameof(limit), limit, null),
    };

    /// <summary>Вес в фунтах с запятой и без лишних нулей: 3, 0,5, 58,5.</summary>
    public static string Pounds(double weight) =>
        Math.Round(weight, 2).ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');

    /// <summary>Разбор веса, введённого игроком: принимает и запятую, и точку. null — не число.</summary>
    public static double? ParsePounds(string text)
    {
        text = text.Trim().Replace(',', '.');
        if (text.Length == 0) return 0;
        return double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double weight) ? weight : null;
    }

    public static string? Weight(CarriedItem item) =>
        item.Weight <= 0 ? null
        : item.Quantity > 1 ? $"{Pounds(item.Weight)} фнт за штуку"
        : $"{Pounds(item.Weight)} фнт";

    /// <summary>Вторая строка предмета в списке: главное о нём и вес.</summary>
    public static string Summary(Character character, CarriedItem item)
    {
        var parts = new List<string?>();
        switch (item)
        {
            case Weapon weapon:
                int bonus = character.DamageBonus(weapon);
                string damage = Format.Dice(weapon.DamageDice) + (bonus == 0 ? "" : Format.Signed(bonus));
                parts.Add($"{damage} {Format.DamageName(weapon.DamageType).ToLowerInvariant()}");
                parts.Add(weapon.Range);
                parts.Add(Weight(weapon));
                break;
            case ArmorPiece piece:
                parts.Add(ArmorType(piece));
                if (piece.Kind == ArmorKind.Body && piece.HasStealthDisadvantage) parts.Add("помеха к Скрытности");
                parts.Add(Weight(piece));
                break;
            default:
                parts.Add(Weight(item) ?? "вес не учитывается");
                break;
        }
        return string.Join(" · ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    private static string ArmorType(ArmorPiece piece) => piece.Kind switch
    {
        ArmorKind.Shield => piece.IsEquipped ? "во второй руке" : "щит",
        ArmorKind.Bonus => "прибавка к классу брони",
        _ => piece.Dexterity switch
        {
            DexterityLimit.Full => "лёгкий доспех",
            DexterityLimit.UpToTwo => "средний доспех",
            _ => "тяжёлый доспех",
        },
    };

    /// <summary>Число справа у надетого предмета и подпись под ним; null — показывать нечего.</summary>
    public static (string Value, string Caption)? WornStat(Character character, CarriedItem item)
    {
        if (item.Quantity > 1) return ($"×{item.Quantity}", Format.Plural(item.Quantity, "штука", "штуки", "штук"));

        return item switch
        {
            ArmorPiece { Kind: ArmorKind.Body } body => (body.ArmorClass.ToString(), "КБ"),
            ArmorPiece piece => (Format.Signed(piece.ArmorClass), "КБ"),
            Weapon weapon => (Format.Signed(character.AttackBonus(weapon)), "атака"),
            _ => null,
        };
    }

    /// <summary>Из чего сложен класс брони: «кольчуга 16 + щит 2». Отрицательное слагаемое идёт с минусом.</summary>
    public static string ArmorClassLine(Character character)
    {
        var parts = character.ArmorClassParts().Select(part => (Name: part.Name.ToLowerInvariant(), part.Value)).ToList();
        int fromEffects = character.ActiveEffects.Sum(effect => effect.ArmorClassBonus);
        if (fromEffects != 0) parts.Add(("эффекты", fromEffects));

        var line = new System.Text.StringBuilder();
        foreach (var (name, value) in parts)
        {
            if (line.Length > 0) line.Append(value < 0 ? " − " : " + ");
            else if (value < 0) line.Append('−');
            line.Append(name).Append(' ').Append(Math.Abs(value));
        }
        return line.ToString();
    }

    public static GearIconKind Icon(CarriedItem item) => item switch
    {
        Weapon { IsMelee: true } => GearIconKind.Melee,
        Weapon => GearIconKind.Ranged,
        ArmorPiece { Kind: ArmorKind.Shield } => GearIconKind.Shield,
        ArmorPiece { Kind: ArmorKind.Bonus } => GearIconKind.Trinket,
        ArmorPiece => GearIconKind.Armor,
        Item thing => thing.Category switch
        {
            ItemCategory.Trinket => GearIconKind.Trinket,
            ItemCategory.Potion => GearIconKind.Potion,
            ItemCategory.Supplies => GearIconKind.Supplies,
            ItemCategory.Papers => GearIconKind.Papers,
            ItemCategory.Tools => GearIconKind.Tools,
            _ => GearIconKind.Gear,
        },
        _ => GearIconKind.Gear,
    };

    /// <summary>Подпись переключателя «надето»: оружие и щит держат в руках.</summary>
    public static string EquippedLabel(CarriedItem item) => item switch
    {
        Weapon => "В руках",
        ArmorPiece { Kind: ArmorKind.Shield } => "В руке",
        _ => "Надето",
    };
}
