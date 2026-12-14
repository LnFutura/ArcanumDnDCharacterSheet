namespace Arcanum.Domain.Creation;

/// <summary>Доспех или щит из таблицы SRD 5.2.1. Из него собирается ArmorPiece персонажа.</summary>
public sealed record ArmorOption(
    string Id,
    string Name,
    ArmorKind Kind,
    int ArmorClass,
    DexterityLimit Dexterity,
    double Weight,
    bool StealthDisadvantage = false,
    int MinStrength = 0)
{
    public ArmorPiece ToPiece() => new()
    {
        Name = Name,
        Kind = Kind,
        ArmorClass = ArmorClass,
        Dexterity = Dexterity,
        Weight = Weight,
        HasStealthDisadvantage = StealthDisadvantage,
        Description = MinStrength > 0 ? $"Нужна Сила {MinStrength}: без неё скорость ниже на 10 фт." : "",
    };
}
