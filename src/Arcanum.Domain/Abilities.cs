namespace Arcanum.Domain;

/// <summary>Шесть характеристик персонажа. Ровно шесть гарантирует сама форма класса.</summary>
public class Abilities
{
    public AbilityScore Strength { get; set; } = new();
    public AbilityScore Dexterity { get; set; } = new();
    public AbilityScore Constitution { get; set; } = new();
    public AbilityScore Intelligence { get; set; } = new();
    public AbilityScore Wisdom { get; set; } = new();
    public AbilityScore Charisma { get; set; } = new();

    /// <summary>Характеристика по варианту перечисления: единственное место, где они сопоставляются.</summary>
    public AbilityScore Get(AbilityType ability) => ability switch
    {
        AbilityType.Strength => Strength,
        AbilityType.Dexterity => Dexterity,
        AbilityType.Constitution => Constitution,
        AbilityType.Intelligence => Intelligence,
        AbilityType.Wisdom => Wisdom,
        AbilityType.Charisma => Charisma,
        _ => throw new ArgumentOutOfRangeException(nameof(ability), ability, null),
    };
}
