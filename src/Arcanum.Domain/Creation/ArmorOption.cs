namespace Arcanum.Domain.Creation;

/// <summary>Доспех из таблицы SRD 5.2.1. MaxDexterity: null — Ловкость прибавляется целиком, 0 — не прибавляется.</summary>
public sealed record ArmorOption(string Id, string Name, int ArmorClass, int? MaxDexterity)
{
    public int DexterityBonus(int modifier) => MaxDexterity is int max ? Math.Min(max, modifier) : modifier;
}
