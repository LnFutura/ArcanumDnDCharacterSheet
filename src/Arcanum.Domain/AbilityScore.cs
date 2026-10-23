namespace Arcanum.Domain;

/// <summary>Одна характеристика: значение и владение спасброском по ней.</summary>
public class AbilityScore
{
    public int Score { get; set; } = 10;
    public bool IsSaveProficient { get; set; }

    // (значение − 10) / 2 с округлением вниз; для значений 1..30 это то же, что Score / 2 − 5,
    // а простое деление (Score − 10) / 2 округляло бы к нулю и давало 0 вместо −1 для значения 9.
    public int Modifier => Score / 2 - 5;
}
