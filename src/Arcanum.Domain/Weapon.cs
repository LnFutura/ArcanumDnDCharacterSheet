namespace Arcanum.Domain;

/// <summary>Оружие персонажа. Бонус попадания и урона считает Character: они зависят от мастерства и эффектов.</summary>
public class Weapon
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public AbilityType Ability { get; set; } = AbilityType.Strength;
    public bool IsProficient { get; set; } = true;
    public string DamageDice { get; set; } = "1d6";
    public DamageType DamageType { get; set; } = DamageType.Slashing;

    /// <summary>Рукопашное оружие: на него действуют прибавки вроде Священного оружия и им атакуют по возможности.</summary>
    public bool IsMelee { get; set; } = true;

    public string Range { get; set; } = "";
    public string Description { get; set; } = "";
}
