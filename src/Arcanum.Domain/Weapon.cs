namespace Arcanum.Domain;

/// <summary>Оружие персонажа. Бонус попадания и урона считает Character: они зависят от мастерства и эффектов.</summary>
public class Weapon : CarriedItem
{
    // Оружие заводят, чтобы им сражаться, поэтому новое сразу в руках. Убранное в рюкзак на «Бое» не показывается.
    public Weapon() => IsEquipped = true;

    public AbilityType Ability { get; set; } = AbilityType.Strength;
    public bool IsProficient { get; set; } = true;
    public string DamageDice { get; set; } = "1d6";
    public DamageType DamageType { get; set; } = DamageType.Slashing;

    /// <summary>Рукопашное оружие: на него действуют прибавки вроде Священного оружия и им атакуют по возможности.</summary>
    public bool IsMelee { get; set; } = true;

    public string Range { get; set; } = "";
}
