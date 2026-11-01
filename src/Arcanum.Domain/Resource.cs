namespace Arcanum.Domain;

public class Resource
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "";
    public int Current { get; set; }
    public int Max { get; set; }
    public RechargeType Recharge { get; set; }

    public string? Damage { get; set; }
    public AbilityType? SaveAbility { get; set; }
    public int? SaveDc { get; set; }

    /// <summary>Заклинание, которое этот заряд накладывает без ячейки, как Кара паладина.</summary>
    public Guid? FreeSpellId { get; set; }

    public void Use(int amount = 1)
    {
        Current = Math.Clamp(Current - amount, 0, Max);
    }

    public void Restore(int amount = 1)
    {
        Current = Math.Clamp(Current + amount, 0, Max);
    }

    public void RestoreAll() => Current = Max;
}
