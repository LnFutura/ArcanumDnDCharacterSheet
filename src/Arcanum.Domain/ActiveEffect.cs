namespace Arcanum.Domain;

/// <summary>Временный эффект на персонаже: от заклинания или особого действия.</summary>
public class ActiveEffect
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>Заклинание или особое действие, которое создало эффект.</summary>
    public Guid? SourceId { get; set; }

    public bool IsConcentration { get; set; }

    /// <summary>Длительность в минутах; null — пока не снимут или до долгого отдыха.</summary>
    public int? DurationMinutes { get; set; }

    public int ArmorClassBonus { get; set; }
    public int MeleeAttackBonus { get; set; }
    public string? AttackDie { get; set; }
    public string? SaveDie { get; set; }

    // Короткий отдых длится час, поэтому к его концу заканчивается всё, что длится не дольше.
    public bool EndsOnShortRest => DurationMinutes is <= Character.ShortRestMinutes;
}
