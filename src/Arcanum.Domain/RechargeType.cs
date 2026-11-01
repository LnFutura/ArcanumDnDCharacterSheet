namespace Arcanum.Domain;

/// <summary>На каком отдыхе восстанавливается ресурс. Долгий отдых восстанавливает и короткие.</summary>
public enum RechargeType
{
    ShortRest,

    /// <summary>Короткий отдых возвращает один заряд, долгий все: так восстанавливается Божественный канал.</summary>
    OneOnShortRest,

    LongRest,
}
