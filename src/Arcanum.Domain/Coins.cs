namespace Arcanum.Domain;

/// <summary>Монеты персонажа по видам: платиновые, золотые, серебряные и медные.</summary>
public class Coins
{
    public int Platinum { get; set; }
    public int Gold { get; set; }
    public int Silver { get; set; }
    public int Copper { get; set; }

    /// <summary>Предел на каждый вид монет: больше на экран не помещается и в игре не бывает.</summary>
    public const int Max = 999_999;

    public bool IsValid => new[] { Platinum, Gold, Silver, Copper }.All(amount => amount is >= 0 and <= Max);
}
