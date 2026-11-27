namespace Arcanum.Domain.Creation;

/// <summary>
/// Предыстория: три характеристики для прибавок, черта происхождения, два навыка и инструмент.
/// Kit равен null у своей предыстории: по SRD она даёт только 50 зм.
/// </summary>
public sealed record BackgroundOption
{
    public const int GoldInsteadOfKit = 50;

    public required string Id { get; init; }
    public required string Name { get; init; }
    public required AbilityType[] Abilities { get; init; }
    public required string Feat { get; init; }
    public required Skill[] Skills { get; init; }
    public required string Tool { get; init; }
    public StartingKit? Kit { get; init; }
}
