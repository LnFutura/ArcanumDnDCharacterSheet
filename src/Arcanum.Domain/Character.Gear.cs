namespace Arcanum.Domain;

/// <summary>
/// Снаряжение персонажа: что надето, сколько всё весит, на что он настроен и из чего складывается класс брони.
/// </summary>
public partial class Character
{
    public const int MaxAttunedItems = 3;
    public const int MaxArmorValue = 30;
    public const int MaxItemQuantity = 9999;
    public const double MaxItemWeight = 9999;

    /// <summary>Сколько фунтов персонаж несёт на каждую единицу Силы.</summary>
    public const int CarryingCapacityPerStrength = 15;

    private const int UnarmoredArmorClass = 10;

    /// <summary>Всё, что персонаж носит с собой: оружие, доспехи и прочие вещи.</summary>
    public IEnumerable<CarriedItem> CarriedItems() => Weapons.Concat<CarriedItem>(Armor).Concat(Items);

    /// <summary>Оружие в руках: только им атакуют на экране «Бой». Убранное в рюкзак там не показывается.</summary>
    public IEnumerable<Weapon> WieldedWeapons() => Weapons.Where(weapon => weapon.IsEquipped);

    public double CarriedWeight => CarriedItems().Sum(item => item.TotalWeight);

    public int CarryingCapacity => Abilities.Strength.Score * CarryingCapacityPerStrength;

    public int AttunedCount => CarriedItems().Count(item => item.IsAttuned);

    /// <summary>
    /// Из чего сложен класс брони без эффектов. Основа — надетый доспех или 10 без него; Ловкость
    /// добавляется настолько, насколько доспех её пропускает; сверху щит и прочие надетые прибавки.
    /// Нулевые слагаемые не показываются.
    /// </summary>
    public List<ArmorClassPart> ArmorClassParts()
    {
        var parts = new List<ArmorClassPart>();
        int dexterity = Abilities.Dexterity.Modifier;
        var body = Armor.FirstOrDefault(piece => piece.IsEquipped && piece.Kind == ArmorKind.Body);
        var shield = Armor.FirstOrDefault(piece => piece.IsEquipped && piece.Kind == ArmorKind.Shield);

        if (body is not null)
        {
            parts.Add(new(body.Name, body.ArmorClass));
            AddModifier(parts, AbilityType.Dexterity, body.DexterityBonus(dexterity));
        }
        else
        {
            bool usesDefense = UsesUnarmoredDefense(shield is not null);
            parts.Add(new(usesDefense ? "Защита без доспехов" : "Без доспехов", UnarmoredArmorClass));
            AddModifier(parts, AbilityType.Dexterity, dexterity);
            if (usesDefense) AddModifier(parts, UnarmoredDefenseAbility!.Value, Abilities.Get(UnarmoredDefenseAbility.Value).Modifier);
        }

        if (shield is not null) parts.Add(new(shield.Name, shield.ArmorClass));
        // Прибавка магического предмета без настройки не действует; доспех и щит защищают и без неё.
        parts.AddRange(Armor
            .Where(piece => piece.IsEquipped && piece.Kind == ArmorKind.Bonus && (!piece.RequiresAttunement || piece.IsAttuned))
            .Select(piece => new ArmorClassPart(piece.Name, piece.ArmorClass)));
        return parts;
    }

    // Защита без доспехов от Мудрости, как у монаха, со щитом не действует; от Телосложения, как у варвара, действует.
    private bool UsesUnarmoredDefense(bool hasShield) =>
        UnarmoredDefenseAbility is AbilityType ability && !(ability == AbilityType.Wisdom && hasShield);

    private static void AddModifier(List<ArmorClassPart> parts, AbilityType ability, int value)
    {
        if (value != 0) parts.Add(new(AbilityName(ability), value));
    }

    private static string AbilityName(AbilityType ability) => ability switch
    {
        AbilityType.Strength => "Сила",
        AbilityType.Dexterity => "Ловкость",
        AbilityType.Constitution => "Телосложение",
        AbilityType.Intelligence => "Интеллект",
        AbilityType.Wisdom => "Мудрость",
        AbilityType.Charisma => "Харизма",
        _ => throw new ArgumentOutOfRangeException(nameof(ability), ability, null),
    };

    public void SetUnarmoredDefense(AbilityType? ability) => UnarmoredDefenseAbility = ability;

    // --- Предметы ---

    public CarriedItem? FindCarried(Guid id) => CarriedItems().FirstOrDefault(item => item.Id == id);

    /// <summary>
    /// Добавить предмет или заменить существующий с тем же номером: форма правки отдаёт предмет целиком.
    /// Возвращает текст ошибки или null.
    /// </summary>
    public string? SaveCarried(CarriedItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Name)) return "У предмета должно быть название.";
        if (item.Quantity is < 1 or > MaxItemQuantity) return $"Количество должно быть от 1 до {MaxItemQuantity}.";
        if (item.Weight is < 0 or > MaxItemWeight) return $"Вес одной штуки должен быть от 0 до {MaxItemWeight} фунтов.";
        if (item is ArmorPiece { ArmorClass: < 0 or > MaxArmorValue }) return $"Класс брони должен быть от 0 до {MaxArmorValue}.";

        var previous = FindCarried(item.Id);
        if (previous is not null && previous.GetType() != item.GetType()) return "Вид предмета изменить нельзя: уберите его и добавьте заново.";

        // Настройку нельзя получить правкой в обход предела: она остаётся такой, какой была.
        item.IsAttuned = item.RequiresAttunement && previous?.IsAttuned == true;
        item.Name = item.Name.Trim();
        item.Description = item.Description.Trim();

        switch (item)
        {
            case Weapon weapon: Put(Weapons, weapon); break;
            case ArmorPiece piece: Put(Armor, piece); break;
            case Item thing: Put(Items, thing); break;
            default: throw new ArgumentOutOfRangeException(nameof(item), item.GetType().Name, null);
        }

        if (item is ArmorPiece { IsEquipped: true } worn) TakeOffOthers(worn);
        return null;
    }

    private static void Put<T>(List<T> items, T item) where T : CarriedItem
    {
        int index = items.FindIndex(existing => existing.Id == item.Id);
        if (index >= 0) items[index] = item;
        else items.Add(item);
    }

    public void RemoveCarried(Guid id)
    {
        Weapons.RemoveAll(item => item.Id == id);
        Armor.RemoveAll(item => item.Id == id);
        Items.RemoveAll(item => item.Id == id);
    }

    public string? SetQuantity(Guid id, int quantity)
    {
        if (FindCarried(id) is not { } item) return NoSuchItem;
        if (quantity < 1) return "Количество должно быть не меньше одного: чтобы избавиться от предмета, уберите его.";
        if (quantity > MaxItemQuantity) return $"Больше {MaxItemQuantity} штук не бывает.";

        item.Quantity = quantity;
        return null;
    }

    /// <summary>
    /// Надеть предмет или взять в руки. Доспех на теле и щит бывают надеты только по одному,
    /// поэтому прежний снимается сам. Возвращает текст ошибки или null.
    /// </summary>
    public string? Equip(Guid id)
    {
        if (FindCarried(id) is not { } item) return NoSuchItem;

        item.IsEquipped = true;
        if (item is ArmorPiece piece) TakeOffOthers(piece);
        return null;
    }

    public string? Unequip(Guid id)
    {
        if (FindCarried(id) is not { } item) return NoSuchItem;

        item.IsEquipped = false;
        return null;
    }

    private void TakeOffOthers(ArmorPiece worn)
    {
        if (worn.Kind == ArmorKind.Bonus) return;

        foreach (var other in Armor.Where(piece => piece.Kind == worn.Kind && piece.Id != worn.Id))
        {
            other.IsEquipped = false;
        }
    }

    /// <summary>Настроиться на магический предмет. Одновременно можно быть настроенным не больше чем на три.</summary>
    public string? Attune(Guid id)
    {
        if (FindCarried(id) is not { } item) return NoSuchItem;
        if (!item.RequiresAttunement) return "Этому предмету настройка не нужна.";
        if (item.IsAttuned) return null;
        if (AttunedCount >= MaxAttunedItems) return $"Настройка уже на {MaxAttunedItems} предметах: сначала снимите её с одного из них.";

        item.IsAttuned = true;
        return null;
    }

    public string? EndAttunement(Guid id)
    {
        if (FindCarried(id) is not { } item) return NoSuchItem;

        item.IsAttuned = false;
        return null;
    }

    public string? SetCoins(int platinum, int gold, int silver, int copper)
    {
        var coins = new Coins { Platinum = platinum, Gold = gold, Silver = silver, Copper = copper };
        if (!coins.IsValid) return CoinsOutOfRange;

        Coins = coins;
        return null;
    }

    private const string NoSuchItem = "Такого предмета нет.";
    private static readonly string CoinsOutOfRange = $"Монет каждого вида может быть от 0 до {Coins.Max}.";
}
