namespace Arcanum.Domain.Creation;

/// <summary>Каким воинским оружием владеет класс. Простым владеют все классы.</summary>
public enum MartialTraining
{
    None,

    /// <summary>Только со свойством «лёгкое», как монах.</summary>
    Light,

    /// <summary>Со свойством «фехтовальное» или «лёгкое», как плут.</summary>
    FinesseOrLight,

    All,
}

/// <summary>Оружие в стартовом наборе. Label — как оно названо в описании набора, если не просто именем.</summary>
public sealed record KitWeapon(string WeaponId, int Count = 1, string? Label = null);

/// <summary>
/// Вещь из стартового набора. Label — как она названа в описании набора, если не просто именем:
/// «20 стрел» в рюкзаке становятся стрелами в количестве 20.
/// </summary>
public sealed record KitItem(string Name, ItemCategory Category, double Weight = 0, int Quantity = 1, string? Label = null)
{
    /// <summary>Символы и фокусировки носят на себе, остальное лежит в рюкзаке.</summary>
    public Item ToItem() => new()
    {
        Name = Name,
        Category = Category,
        Weight = Weight,
        Quantity = Quantity,
        IsEquipped = Category == ItemCategory.Trinket,
    };
}

/// <summary>Стартовый набор класса или предыстории. Оружие и доспех отдельно от прочих вещей: по ним считаются атаки и КБ.</summary>
public sealed record StartingKit
{
    public string? ArmorId { get; init; }
    public bool HasShield { get; init; }
    public KitWeapon[] Weapons { get; init; } = [];
    public KitItem[] Items { get; init; } = [];
    public int Gold { get; init; }

    /// <summary>Состав набора одной строкой, как в книге правил.</summary>
    public string Describe()
    {
        var parts = new List<string>();
        if (ArmorId is not null) parts.Add(CreationCatalog.Armor(ArmorId).Name);
        if (HasShield) parts.Add("Щит");
        parts.AddRange(Weapons.Select(w => w.Label ?? CreationCatalog.Weapon(w.WeaponId).Name));
        parts.AddRange(Items.Select(item => item.Label ?? item.Name));
        if (Gold > 0) parts.Add($"{Gold} зм");
        return string.Join(", ", parts);
    }
}

/// <summary>Класс персонажа 1 уровня по SRD 5.2.1: то, что нужно мастеру создания.</summary>
public sealed record ClassOption
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required int HitDie { get; init; }
    public required AbilityType[] PrimaryAbilities { get; init; }
    public required AbilityType[] SavingThrows { get; init; }
    public required int SkillCount { get; init; }

    /// <summary>Навыки на выбор. Пустой список — любые, как у барда.</summary>
    public Skill[] SkillOptions { get; init; } = [];

    /// <summary>Строка таблицы «Стандартный набор по классам»: значения в порядке AbilityType.</summary>
    public required int[] RecommendedScores { get; init; }

    public MartialTraining MartialTraining { get; init; }
    public int WeaponMasteryCount { get; init; }

    /// <summary>Мастерство только с рукопашным оружием, как у варвара.</summary>
    public bool MastersMeleeOnly { get; init; }

    /// <summary>Вторая характеристика защиты без доспехов: Телосложение у варвара, Мудрость у монаха.</summary>
    public AbilityType? UnarmoredDefense { get; init; }

    public string[] Tools { get; init; } = [];
    public required StartingKit[] Kits { get; init; }
    public required int GoldInsteadOfKit { get; init; }

    public AbilityType? SpellcastingAbility { get; init; }
    public int Cantrips { get; init; }
    public int PreparedSpells { get; init; }
    public int SpellSlots { get; init; }

    /// <summary>Ячейки возвращаются и на коротком отдыхе, как у колдуна.</summary>
    public bool RestoresSlotsOnShortRest { get; init; }

    public bool IsProficientWith(WeaponOption weapon) => !weapon.IsMartial || MartialTraining switch
    {
        MartialTraining.All => true,
        MartialTraining.FinesseOrLight => weapon.Has(WeaponProperty.Finesse | WeaponProperty.Light),
        MartialTraining.Light => weapon.Has(WeaponProperty.Light),
        _ => false,
    };

    /// <summary>Можно ли выбрать это оружие для умения «Мастерство оружия».</summary>
    public bool CanMaster(WeaponOption weapon) =>
        WeaponMasteryCount > 0 && IsProficientWith(weapon) && !(MastersMeleeOnly && weapon.IsRanged);

    public bool OffersSkill(Skill skill) => SkillOptions.Length == 0 || SkillOptions.Contains(skill);
}
