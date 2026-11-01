namespace Arcanum.Client.Components;

/// <summary>Что делает панель хитов.</summary>
public enum HpMode
{
    Damage,
    Heal,
    Temp,
}

public static class HpModeExtensions
{
    public static string CssClass(this HpMode mode) => mode switch
    {
        HpMode.Damage => "dmg",
        HpMode.Heal => "heal",
        HpMode.Temp => "temp",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
    };
}
