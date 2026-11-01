namespace Arcanum.Domain;

/// <summary>Что сделает удар с персонажем. Один расчёт и для предпросмотра, и для применения.</summary>
/// <param name="Taken">Урон после защит, вместе с поглощённым временными хитами.</param>
/// <param name="Relation">Защита, которая изменила урон; null — защиты от этого типа нет.</param>
/// <param name="AbsorbedByTemp">Сколько поглотили временные хиты.</param>
/// <param name="HitPointsAfter">Хиты после удара.</param>
/// <param name="TempAfter">Временные хиты после удара.</param>
/// <param name="DeathFailures">Сколько провалов спасброска от смерти добавит удар.</param>
/// <param name="IsFatal">Удар убивает сразу, без спасбросков.</param>
/// <param name="ConcentrationDc">Сложность проверки концентрации; null — проверки нет.</param>
/// <param name="EndsConcentration">Концентрация спадает без проверки: персонаж теряет сознание или умирает.</param>
public sealed record DamageOutcome(
    int Taken,
    DamageRelation? Relation,
    int AbsorbedByTemp,
    int HitPointsAfter,
    int TempAfter,
    int DeathFailures,
    bool IsFatal,
    int? ConcentrationDc,
    bool EndsConcentration);
