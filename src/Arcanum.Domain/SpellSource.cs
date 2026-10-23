namespace Arcanum.Domain;

/// <summary>Откуда заклинание: из справочника SRD (только чтение) или создано игроком.</summary>
public enum SpellSource
{
    Srd,
    Custom,
}
