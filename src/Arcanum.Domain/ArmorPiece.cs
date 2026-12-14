namespace Arcanum.Domain;

public enum ArmorKind
{
    /// <summary>Доспех на теле: задаёт основу класса брони. Надет может быть только один.</summary>
    Body,

    /// <summary>Щит: прибавка к классу брони. В руке может быть только один.</summary>
    Shield,

    /// <summary>Любая другая прибавка к классу брони, например кольцо защиты.</summary>
    Bonus,
}

/// <summary>Сколько Ловкости доспех пропускает в класс брони: лёгкий всю, средний до +2, тяжёлый нисколько.</summary>
public enum DexterityLimit
{
    Full,
    UpToTwo,
    None,
}

/// <summary>
/// Доспех, щит или предмет с прибавкой к классу брони. Сам класс брони считает Character из надетого
/// и из характеристик, поэтому после смены Ловкости или доспеха число не нужно править руками.
/// </summary>
public class ArmorPiece : CarriedItem
{
    public const int MaxDexterityInMedium = 2;

    public ArmorPiece() => IsEquipped = true;

    public ArmorKind Kind { get; set; }

    /// <summary>У доспеха на теле — его класс брони без Ловкости, у щита и прочего — прибавка.</summary>
    public int ArmorClass { get; set; }

    /// <summary>Имеет смысл только у доспеха на теле.</summary>
    public DexterityLimit Dexterity { get; set; }

    /// <summary>В таком доспехе проверки Скрытности совершаются с помехой. Экран это только показывает.</summary>
    public bool HasStealthDisadvantage { get; set; }

    public int DexterityBonus(int modifier) => Dexterity switch
    {
        DexterityLimit.Full => modifier,
        DexterityLimit.UpToTwo => Math.Min(MaxDexterityInMedium, modifier),
        _ => 0,
    };
}
