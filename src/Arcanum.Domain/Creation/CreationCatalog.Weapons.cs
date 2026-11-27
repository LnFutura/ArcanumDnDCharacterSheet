using static Arcanum.Domain.DamageType;
using static Arcanum.Domain.Creation.WeaponMastery;
using static Arcanum.Domain.Creation.WeaponProperty;

namespace Arcanum.Domain.Creation;

public static partial class CreationCatalog
{
    /// <summary>Таблица оружия SRD 5.2.1, в порядке книги: простое, затем воинское.</summary>
    public static IReadOnlyList<WeaponOption> Weapons { get; } =
    [
        // Простое рукопашное
        new("club", "Дубинка", false, false, "1d4", Bludgeoning, Slow, Light),
        new("dagger", "Кинжал", false, false, "1d4", Piercing, Nick, Finesse | Light | Thrown, Range: 20, LongRange: 60),
        new("greatclub", "Палица", false, false, "1d8", Bludgeoning, Push, TwoHanded),
        new("handaxe", "Ручной топор", false, false, "1d6", Slashing, Vex, Light | Thrown, Range: 20, LongRange: 60),
        new("javelin", "Метательное копьё", false, false, "1d6", Piercing, Slow, Thrown, Range: 30, LongRange: 120),
        new("light-hammer", "Лёгкий молот", false, false, "1d4", Bludgeoning, Nick, Light | Thrown, Range: 20, LongRange: 60),
        new("mace", "Булава", false, false, "1d6", Bludgeoning, Sap),
        new("quarterstaff", "Боевой посох", false, false, "1d6", Bludgeoning, Topple, Versatile, "1d8"),
        new("sickle", "Серп", false, false, "1d4", Slashing, Nick, Light),
        new("spear", "Копьё", false, false, "1d6", Piercing, Sap, Thrown | Versatile, "1d8", 20, 60),

        // Простое дальнобойное
        new("dart", "Дротик", false, true, "1d4", Piercing, Vex, Finesse | Thrown, Range: 20, LongRange: 60),
        new("light-crossbow", "Лёгкий арбалет", false, true, "1d8", Piercing, Slow, Ammunition | Loading | TwoHanded, Range: 80, LongRange: 320),
        new("shortbow", "Короткий лук", false, true, "1d6", Piercing, Vex, Ammunition | TwoHanded, Range: 80, LongRange: 320),
        new("sling", "Праща", false, true, "1d4", Bludgeoning, Slow, Ammunition, Range: 30, LongRange: 120),

        // Воинское рукопашное
        new("battleaxe", "Боевой топор", true, false, "1d8", Slashing, Topple, Versatile, "1d10"),
        new("flail", "Цеп", true, false, "1d8", Bludgeoning, Sap),
        new("glaive", "Глефа", true, false, "1d10", Slashing, Graze, Heavy | Reach | TwoHanded),
        new("greataxe", "Секира", true, false, "1d12", Slashing, Cleave, Heavy | TwoHanded),
        new("greatsword", "Двуручный меч", true, false, "2d6", Slashing, Graze, Heavy | TwoHanded),
        new("halberd", "Алебарда", true, false, "1d10", Slashing, Cleave, Heavy | Reach | TwoHanded),
        new("lance", "Кавалерийское копьё", true, false, "1d10", Piercing, Topple, Heavy | Reach | TwoHanded),
        new("longsword", "Длинный меч", true, false, "1d8", Slashing, Sap, Versatile, "1d10"),
        new("maul", "Двуручный молот", true, false, "2d6", Bludgeoning, Topple, Heavy | TwoHanded),
        new("morningstar", "Моргенштерн", true, false, "1d8", Piercing, Sap),
        new("pike", "Пика", true, false, "1d10", Piercing, Push, Heavy | Reach | TwoHanded),
        new("rapier", "Рапира", true, false, "1d8", Piercing, Vex, Finesse),
        new("scimitar", "Скимитар", true, false, "1d6", Slashing, Nick, Finesse | Light),
        new("shortsword", "Короткий меч", true, false, "1d6", Piercing, Vex, Finesse | Light),
        new("trident", "Трезубец", true, false, "1d8", Piercing, Topple, Thrown | Versatile, "1d10", 20, 60),
        new("warhammer", "Боевой молот", true, false, "1d8", Bludgeoning, Push, Versatile, "1d10"),
        new("war-pick", "Боевая кирка", true, false, "1d8", Piercing, Sap, Versatile, "1d10"),
        new("whip", "Кнут", true, false, "1d4", Slashing, Slow, Finesse | Reach),

        // Воинское дальнобойное
        new("blowgun", "Духовая трубка", true, true, "1", Piercing, Vex, Ammunition | Loading, Range: 25, LongRange: 100),
        new("hand-crossbow", "Ручной арбалет", true, true, "1d6", Piercing, Vex, Ammunition | Light | Loading, Range: 30, LongRange: 120),
        new("heavy-crossbow", "Тяжёлый арбалет", true, true, "1d10", Piercing, Push, Ammunition | Heavy | Loading | TwoHanded, Range: 100, LongRange: 400),
        new("longbow", "Длинный лук", true, true, "1d8", Piercing, Slow, Ammunition | Heavy | TwoHanded, Range: 150, LongRange: 600),
        new("musket", "Мушкет", true, true, "1d12", Piercing, Slow, Ammunition | Loading | TwoHanded, Range: 40, LongRange: 120),
        new("pistol", "Пистолет", true, true, "1d10", Piercing, Vex, Ammunition | Loading, Range: 30, LongRange: 90),
    ];

    /// <summary>Доспехи из стартовых наборов. Остальная таблица доспехов понадобится редактору.</summary>
    public static IReadOnlyList<ArmorOption> Armors { get; } =
    [
        new("leather", "Кожаный доспех", 11, null),
        new("studded-leather", "Проклёпанный кожаный доспех", 12, null),
        new("chain-shirt", "Кольчужная рубаха", 13, 2),
        new("chain-mail", "Кольчуга", 16, 0),
    ];

    public const int ShieldBonus = 2;
}
