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

    /// <summary>
    /// Сколько заклинаний 1 уровня и выше можно держать подготовленными. 0 — учёт не ведётся,
    /// и накладывать можно любое известное: так было до появления отметок.
    /// </summary>
    public int PreparedLimit { get; set; }

    /// <summary>Отмеченные как подготовленные. Заговоры сюда не входят: они готовы всегда.</summary>
    public List<Guid> PreparedSpellIds { get; set; } = [];

    public bool TracksPrepared => PreparedLimit > 0;

    public SpellSlotLevel? Slot(int level) => SlotLevels.FirstOrDefault(s => s.Level == level);

    /// <summary>
    /// Самые слабые ячейки, которыми накладывается заклинание такого уровня, даже если они сейчас потрачены.
    /// У колдуна все ячейки одного уровня, поэтому для заклинания 1 уровня это могут быть ячейки 3-го.
    /// </summary>
    public SpellSlotLevel? SlotFor(int spellLevel) =>
        SlotLevels.Where(s => s.Level >= spellLevel).MinBy(s => s.Level);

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
