namespace Arcanum.Domain;

/// <summary>Колдовство персонажа: заклинательная характеристика, ячейки по уровням и известные заклинания.</summary>
public class Spellcasting
{
    public AbilityType Ability { get; set; }
    public List<SpellSlotLevel> SlotLevels { get; set; } = [];

    /// <summary>Ячейки возвращаются и на коротком отдыхе, как у колдуна.</summary>
    public bool RestoresSlotsOnShortRest { get; set; }

    // Персонаж хранит только ссылки на заклинания; сами карточки лежат в справочнике (агрегат Spell).
    public List<Guid> KnownSpellIds { get; set; } = [];

    public SpellSlotLevel? Slot(int level) => SlotLevels.FirstOrDefault(s => s.Level == level);

    /// <summary>Потратить ячейку указанного уровня. Возвращает false, если такого уровня нет или ячейки кончились.</summary>
    public bool SpendSlot(int level) => Slot(level)?.Spend() ?? false;

    public void RestoreSlot(int level) => Slot(level)?.Restore();

    public void RestoreAllSlots()
    {
        foreach (var slot in SlotLevels)
        {
            slot.RestoreAll();
        }
    }
}
