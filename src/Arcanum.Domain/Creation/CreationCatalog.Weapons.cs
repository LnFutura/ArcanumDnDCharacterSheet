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
        new("club", "Дубинка", false, false, "1d4", Bludgeoning, Slow, 2, Light),
        new("dagger", "Кинжал", false, false, "1d4", Piercing, Nick, 1, Finesse | Light | Thrown, Range: 20, LongRange: 60),
        new("greatclub", "Палица", false, false, "1d8", Bludgeoning, Push, 10, TwoHanded),
        new("handaxe", "Ручной топор", false, false, "1d6", Slashing, Vex, 2, Light | Thrown, Range: 20, LongRange: 60),
        new("javelin", "Метательное копьё", false, false, "1d6", Piercing, Slow, 2, Thrown, Range: 30, LongRange: 120),
        new("light-hammer", "Лёгкий молот", false, false, "1d4", Bludgeoning, Nick, 2, Light | Thrown, Range: 20, LongRange: 60),
        new("mace", "Булава", false, false, "1d6", Bludgeoning, Sap, 4),
        new("quarterstaff", "Боевой посох", false, false, "1d6", Bludgeoning, Topple, 4, Versatile, "1d8"),
        new("sickle", "Серп", false, false, "1d4", Slashing, Nick, 2, Light),
        new("spear", "Копьё", false, false, "1d6", Piercing, Sap, 3, Thrown | Versatile, "1d8", 20, 60),

        // Простое дальнобойное
        new("dart", "Дротик", false, true, "1d4", Piercing, Vex, 0.25, Finesse | Thrown, Range: 20, LongRange: 60),
        new("light-crossbow", "Лёгкий арбалет", false, true, "1d8", Piercing, Slow, 5, Ammunition | Loading | TwoHanded, Range: 80, LongRange: 320),
        new("shortbow", "Короткий лук", false, true, "1d6", Piercing, Vex, 2, Ammunition | TwoHanded, Range: 80, LongRange: 320),
        new("sling", "Праща", false, true, "1d4", Bludgeoning, Slow, 0, Ammunition, Range: 30, LongRange: 120),

        // Воинское рукопашное
        new("battleaxe", "Боевой топор", true, false, "1d8", Slashing, Topple, 4, Versatile, "1d10"),
        new("flail", "Цеп", true, false, "1d8", Bludgeoning, Sap, 2),
        new("glaive", "Глефа", true, false, "1d10", Slashing, Graze, 6, Heavy | Reach | TwoHanded),
        new("greataxe", "Секира", true, false, "1d12", Slashing, Cleave, 7, Heavy | TwoHanded),
        new("greatsword", "Двуручный меч", true, false, "2d6", Slashing, Graze, 6, Heavy | TwoHanded),
        new("halberd", "Алебарда", true, false, "1d10", Slashing, Cleave, 6, Heavy | Reach | TwoHanded),
        new("lance", "Кавалерийское копьё", true, false, "1d10", Piercing, Topple, 6, Heavy | Reach | TwoHanded),
        new("longsword", "Длинный меч", true, false, "1d8", Slashing, Sap, 3, Versatile, "1d10"),
        new("maul", "Двуручный молот", true, false, "2d6", Bludgeoning, Topple, 10, Heavy | TwoHanded),
        new("morningstar", "Моргенштерн", true, false, "1d8", Piercing, Sap, 4),
        new("pike", "Пика", true, false, "1d10", Piercing, Push, 18, Heavy | Reach | TwoHanded),
        new("rapier", "Рапира", true, false, "1d8", Piercing, Vex, 2, Finesse),
        new("scimitar", "Скимитар", true, false, "1d6", Slashing, Nick, 3, Finesse | Light),
        new("shortsword", "Короткий меч", true, false, "1d6", Piercing, Vex, 2, Finesse | Light),
        new("trident", "Трезубец", true, false, "1d8", Piercing, Topple, 4, Thrown | Versatile, "1d10", 20, 60),
        new("warhammer", "Боевой молот", true, false, "1d8", Bludgeoning, Push, 5, Versatile, "1d10"),
        new("war-pick", "Боевая кирка", true, false, "1d8", Piercing, Sap, 2, Versatile, "1d10"),
        new("whip", "Кнут", true, false, "1d4", Slashing, Slow, 3, Finesse | Reach),

        // Воинское дальнобойное
        new("blowgun", "Духовая трубка", true, true, "1", Piercing, Vex, 1, Ammunition | Loading, Range: 25, LongRange: 100),
        new("hand-crossbow", "Ручной арбалет", true, true, "1d6", Piercing, Vex, 3, Ammunition | Light | Loading, Range: 30, LongRange: 120),
        new("heavy-crossbow", "Тяжёлый арбалет", true, true, "1d10", Piercing, Push, 18, Ammunition | Heavy | Loading | TwoHanded, Range: 100, LongRange: 400),
        new("longbow", "Длинный лук", true, true, "1d8", Piercing, Slow, 2, Ammunition | Heavy | TwoHanded, Range: 150, LongRange: 600),
        new("musket", "Мушкет", true, true, "1d12", Piercing, Slow, 10, Ammunition | Loading | TwoHanded, Range: 40, LongRange: 120),
        new("pistol", "Пистолет", true, true, "1d10", Piercing, Vex, 3, Ammunition | Loading, Range: 30, LongRange: 90),
    ];

    /// <summary>Таблица доспехов SRD 5.2.1: лёгкие, средние, тяжёлые и щит.</summary>
    public static IReadOnlyList<ArmorOption> Armors { get; } =
    [
        new("padded", "Стёганый доспех", ArmorKind.Body, 11, DexterityLimit.Full, 8, StealthDisadvantage: true),
        new("leather", "Кожаный доспех", ArmorKind.Body, 11, DexterityLimit.Full, 10),
        new("studded-leather", "Проклёпанный кожаный доспех", ArmorKind.Body, 12, DexterityLimit.Full, 13),

        new("hide", "Шкурный доспех", ArmorKind.Body, 12, DexterityLimit.UpToTwo, 12),
        new("chain-shirt", "Кольчужная рубаха", ArmorKind.Body, 13, DexterityLimit.UpToTwo, 20),
        new("scale-mail", "Чешуйчатый доспех", ArmorKind.Body, 14, DexterityLimit.UpToTwo, 45, StealthDisadvantage: true),
        new("breastplate", "Нагрудник", ArmorKind.Body, 14, DexterityLimit.UpToTwo, 20),
        new("half-plate", "Полулаты", ArmorKind.Body, 15, DexterityLimit.UpToTwo, 40, StealthDisadvantage: true),

        new("ring-mail", "Колечный доспех", ArmorKind.Body, 14, DexterityLimit.None, 40, StealthDisadvantage: true),
        new("chain-mail", "Кольчуга", ArmorKind.Body, 16, DexterityLimit.None, 55, StealthDisadvantage: true, MinStrength: 13),
        new("splint", "Наборный доспех", ArmorKind.Body, 17, DexterityLimit.None, 60, StealthDisadvantage: true, MinStrength: 15),
        new("plate", "Латы", ArmorKind.Body, 18, DexterityLimit.None, 65, StealthDisadvantage: true, MinStrength: 15),

        new(ShieldId, "Щит", ArmorKind.Shield, 2, DexterityLimit.None, 6),
    ];

    public const string ShieldId = "shield";
}
