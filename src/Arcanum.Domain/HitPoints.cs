namespace Arcanum.Domain;

public class HitPoints
{
    public int Current { get; set; }
    public int Max { get; set; }
    public int Temp { get; set; }

    public void TakeDamage(int amount)
    {
        int damage = Math.Max(0, amount);
        int fromTemp = Math.Min(damage, Temp);
        Temp -= fromTemp;
        Current = Math.Max(0, Current - (damage - fromTemp));
    }

    public void Heal(int amount)
    {
        Current = Math.Min(Max, Current + Math.Max(0, amount));
    }

    // Временные хиты не складываются. Правила дают выбор между старыми и новыми, но меньшие
    // выбирать незачем, поэтому остаётся большее значение.
    public void SetTemp(int amount)
    {
        Temp = TempAfter(amount);
    }

    public int TempAfter(int amount) => Math.Max(Temp, amount);
}
