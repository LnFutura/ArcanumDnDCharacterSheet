namespace Arcanum.Domain;

/// <summary>Спасброски от смерти: до трёх успехов и трёх провалов, значимы при нуле хитов.</summary>
public class DeathSaves
{
    public const int Limit = 3;

    public int Successes { get; set; }
    public int Failures { get; set; }

    public void AddSuccess() => Successes = Math.Min(Limit, Successes + 1);

    public void AddFailure() => Failures = Math.Min(Limit, Failures + 1);

    public bool IsStable => Successes == Limit;

    /// <summary>Провалы от урона при нуле хитов. Урон снимает стабильность, и счёт начинается заново.</summary>
    public void AddDamageFailures(int count)
    {
        if (IsStable) Reset();
        Failures = Math.Min(Limit, Failures + count);
    }

    /// <summary>Смерть без спасбросков приравнена к трём провалам: отдельное состояние не нужно.</summary>
    public void MarkDead() => Failures = Limit;

    /// <summary>Задать точные значения, например по клику на кружок на экране.</summary>
    public void Set(int successes, int failures)
    {
        Successes = Math.Clamp(successes, 0, Limit);
        Failures = Math.Clamp(failures, 0, Limit);
    }

    public void Reset() => Set(0, 0);
}
