namespace Arcanum.Domain.Creation;

[Flags]
public enum WeaponProperty
{
    None = 0,
    Finesse = 1,
    Light = 2,
    Heavy = 4,
    TwoHanded = 8,
    Versatile = 16,
    Thrown = 32,
    Reach = 64,
    Ammunition = 128,
    Loading = 256,
}

public enum WeaponMastery
{
    Cleave,
    Graze,
    Nick,
    Push,
    Sap,
    Slow,
    Topple,
    Vex,
}

/// <summary>
/// Вид оружия из таблицы SRD 5.2.1. Из него мастер создания собирает Weapon персонажа:
/// тот хранит уже готовые числа и текст и о таблице не знает.
/// </summary>
public sealed record WeaponOption(
    string Id,
    string Name,
    bool IsMartial,
    bool IsRanged,
    string DamageDice,
    DamageType DamageType,
    WeaponMastery Mastery,
    WeaponProperty Properties = WeaponProperty.None,
    string? VersatileDice = null,
    int Range = 0,
    int LongRange = 0)
{
    public bool Has(WeaponProperty property) => (Properties & property) != 0;

    /// <summary>
    /// Характеристика атаки: дальнобойное бьёт Ловкостью, рукопашное Силой, фехтовальное — той,
    /// у которой модификатор выше.
    /// </summary>
    public AbilityType AbilityFor(Abilities abilities)
    {
        var usual = IsRanged ? AbilityType.Dexterity : AbilityType.Strength;
        if (!Has(WeaponProperty.Finesse)) return usual;

        int strength = abilities.Strength.Modifier;
        int dexterity = abilities.Dexterity.Modifier;
        return dexterity > strength ? AbilityType.Dexterity
            : strength > dexterity ? AbilityType.Strength
            : usual;
    }

    public string RangeText
    {
        get
        {
            string distance = $"{Range}/{LongRange} фт";
            if (IsRanged) return distance;

            string reach = Has(WeaponProperty.Reach) ? "10 фт" : "5 фт";
            return Has(WeaponProperty.Thrown) ? $"{reach}, бросок {distance}" : reach;
        }
    }

    /// <summary>Свойства словами. Мастерство описывается, только если персонаж им владеет: иначе оно не действует.</summary>
    public string Describe(bool hasMastery, int count = 1)
    {
        var sentences = new List<string>();

        var properties = PropertyNames();
        if (properties.Count > 0)
        {
            string list = string.Join(", ", properties);
            sentences.Add(char.ToUpper(list[0]) + list[1..] + ".");
        }
        if (count > 1) sentences.Add($"В запасе: {count}.");
        if (hasMastery) sentences.Add($"Мастерство «{Mastery.Title()}»: {Mastery.Description()}");

        return string.Join(" ", sentences);
    }

    public Weapon ToWeapon(Abilities abilities, bool isProficient, bool hasMastery, int count = 1) => new()
    {
        Name = Name,
        Ability = AbilityFor(abilities),
        IsProficient = isProficient,
        DamageDice = DamageDice,
        DamageType = DamageType,
        IsMelee = !IsRanged,
        Range = RangeText,
        Description = Describe(hasMastery, count),
    };

    private List<string> PropertyNames()
    {
        var names = new List<string>();
        if (Has(WeaponProperty.Finesse)) names.Add("фехтовальное");
        if (Has(WeaponProperty.Light)) names.Add("лёгкое");
        if (Has(WeaponProperty.Heavy)) names.Add("тяжёлое");
        if (Has(WeaponProperty.TwoHanded)) names.Add("двуручное");
        if (Has(WeaponProperty.Versatile)) names.Add($"универсальное ({VersatileDice} двумя руками)");
        if (Has(WeaponProperty.Thrown)) names.Add("метательное");
        if (Has(WeaponProperty.Reach)) names.Add("досягаемость");
        if (Has(WeaponProperty.Ammunition)) names.Add("боеприпасы");
        if (Has(WeaponProperty.Loading)) names.Add("перезарядка");
        return names;
    }
}

public static class WeaponMasteryExtensions
{
    public static string Title(this WeaponMastery mastery) => mastery switch
    {
        WeaponMastery.Cleave => "Рассечение",
        WeaponMastery.Graze => "Задевание",
        WeaponMastery.Nick => "Надрез",
        WeaponMastery.Push => "Толчок",
        WeaponMastery.Sap => "Ослабление",
        WeaponMastery.Slow => "Замедление",
        WeaponMastery.Topple => "Опрокидывание",
        WeaponMastery.Vex => "Изматывание",
        _ => throw new ArgumentOutOfRangeException(nameof(mastery), mastery, null),
    };

    public static string Description(this WeaponMastery mastery) => mastery switch
    {
        WeaponMastery.Cleave =>
            "при попадании рукопашной атакой можно атаковать этим оружием второе существо в 5 фт от первого и в пределах досягаемости. " +
            "Модификатор характеристики к урону по второй цели не добавляется, если он не отрицательный. Раз за ход.",
        WeaponMastery.Graze =>
            "при промахе цель всё равно получает урон, равный модификатору характеристики, которой совершалась атака.",
        WeaponMastery.Nick =>
            "дополнительную атаку лёгким оружием можно совершить в составе действия «Атака», а не бонусным действием. Раз за ход.",
        WeaponMastery.Push =>
            "при попадании можно оттолкнуть существо Большого размера или меньше на 10 фт от себя.",
        WeaponMastery.Sap =>
            "при попадании цель совершает следующий бросок атаки с помехой до начала вашего следующего хода.",
        WeaponMastery.Slow =>
            "при попадании и нанесении урона скорость цели уменьшается на 10 фт до начала вашего следующего хода.",
        WeaponMastery.Topple =>
            "при попадании цель совершает спасбросок Телосложения (Сл 8 + модификатор характеристики атаки + бонус мастерства) или падает ничком.",
        WeaponMastery.Vex =>
            "при попадании и нанесении урона следующая ваша атака по этой цели до конца вашего следующего хода совершается с преимуществом.",
        _ => throw new ArgumentOutOfRangeException(nameof(mastery), mastery, null),
    };
}
