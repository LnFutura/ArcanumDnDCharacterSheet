namespace Arcanum.Domain;

/// <summary>Отношение персонажа к типу урона: сопротивление (½), иммунитет (0), уязвимость (×2).</summary>
public enum DamageRelation
{
    Resist,
    Immune,
    Vulnerable,
}
