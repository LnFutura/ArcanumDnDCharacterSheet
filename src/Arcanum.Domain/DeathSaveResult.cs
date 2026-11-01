namespace Arcanum.Domain;

/// <summary>Чем закончился спасбросок от смерти.</summary>
public enum DeathSaveResult
{
    Success,
    Failure,

    /// <summary>На кубике 1: сразу два провала.</summary>
    RolledOne,

    /// <summary>На кубике 20: персонаж приходит в сознание с 1 хитом.</summary>
    RolledTwenty,
}
