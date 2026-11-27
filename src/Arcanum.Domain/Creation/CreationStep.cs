namespace Arcanum.Domain.Creation;

/// <summary>Шаги мастера создания персонажа, в порядке показа.</summary>
public enum CreationStep
{
    Class,
    Background,
    Species,
    Abilities,
    ClassChoices,
    Equipment,
    Details,
    Summary,
}

/// <summary>Способ получить шесть значений характеристик по SRD 5.2.1.</summary>
public enum AbilityMethod
{
    StandardArray,

    /// <summary>Игрок бросает кости сам и вводит шесть сумм: костей в приложении нет.</summary>
    Rolled,

    PointBuy,
}
