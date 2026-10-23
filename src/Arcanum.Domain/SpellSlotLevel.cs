namespace Arcanum.Domain;

/// <summary>Ячейки заклинаний одного уровня: сколько осталось и сколько всего.</summary>
public class SpellSlotLevel
{
    public int Level { get; set; }
    public int Current { get; set; }
    public int Max { get; set; }

    /// <summary>Потратить одну ячейку. Возвращает false, если тратить нечего.</summary>
    public bool Spend()
    {
        if (Current <= 0) return false;
        Current--;
        return true;
    }

    public void Restore() => Current = Math.Min(Max, Current + 1);

    public void RestoreAll() => Current = Max;
}
