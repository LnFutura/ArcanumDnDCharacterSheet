namespace Arcanum.Domain;

/// <summary>Защита персонажа от одного типа урона.</summary>
public class Defense
{
    public DamageType DamageType { get; set; }
    public DamageRelation Relation { get; set; }

    /// <summary>Урон после защиты: сопротивление делит пополам с округлением вниз, иммунитет обнуляет, уязвимость удваивает.</summary>
    public int Apply(int amount) => Relation switch
    {
        DamageRelation.Resist => amount / 2,
        DamageRelation.Immune => 0,
        DamageRelation.Vulnerable => amount * 2,
        _ => amount,
    };
}
