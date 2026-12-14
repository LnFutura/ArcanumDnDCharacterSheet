namespace Arcanum.Domain;

/// <summary>Вид вещи: по нему экран «Снаряжение» собирает вещи в группы и выбирает значок.</summary>
public enum ItemCategory
{
    /// <summary>Символы, фокусировки и украшения: то, что носят на себе.</summary>
    Trinket,
    Potion,
    Supplies,
    Gear,
    Papers,
    Tools,
}

/// <summary>Вещь, которая не участвует в расчётах: зелье, верёвка, книга. Оружие и доспехи хранятся отдельно.</summary>
public class Item : CarriedItem
{
    public ItemCategory Category { get; set; } = ItemCategory.Gear;
}
