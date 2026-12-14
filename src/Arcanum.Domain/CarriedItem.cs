namespace Arcanum.Domain;

/// <summary>
/// Общее у всего, что персонаж носит с собой: оружия, доспехов и прочих вещей. По этим полям
/// экран «Снаряжение» считает вес и делит вещи на надетые и лежащие в рюкзаке.
/// </summary>
public abstract class CarriedItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int Quantity { get; set; } = 1;

    /// <summary>Вес одной штуки в фунтах; 0 — вес не учитывается.</summary>
    public double Weight { get; set; }

    /// <summary>Надето или в руках. Оружие в руках видно на экране «Бой», надетый доспех входит в класс брони.</summary>
    public bool IsEquipped { get; set; }

    /// <summary>Магический предмет, свойства которого работают только после настройки.</summary>
    public bool RequiresAttunement { get; set; }

    public bool IsAttuned { get; set; }

    public double TotalWeight => Weight * Quantity;
}
