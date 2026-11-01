namespace Arcanum.Domain;

/// <summary>
/// Особое действие класса или вида. Отдельно от Resource: один запас может питать несколько действий,
/// как Божественный канал питает Священное оружие и Божественное чувство.
/// </summary>
public class SpecialAction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>Что тратится за ход; null — ничего, как у Священного оружия, которое идёт вместе с атакой.</summary>
    public ActionKind? Kind { get; set; }

    public Guid? ResourceId { get; set; }
    public int Cost { get; set; } = 1;

    /// <summary>Лечит на столько, сколько игрок потратил из запаса, как Наложение рук. Cost тогда не учитывается.</summary>
    public bool IsHealing { get; set; }

    /// <summary>Сколько минут длится эффект; null — действие эффекта не оставляет.</summary>
    public int? EffectMinutes { get; set; }

    /// <summary>Характеристика, модификатор которой эффект прибавляет к рукопашным атакам, минимум +1.</summary>
    public AbilityType? MeleeBonusAbility { get; set; }
}
