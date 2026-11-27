namespace Arcanum.Domain.Creation;

/// <summary>Особенность вида, линии или черта: название и текст для листа персонажа.</summary>
public sealed record TraitOption(string Name, string Description)
{
    public Feature ToFeature() => new() { Name = Name, Description = Description };
}

/// <summary>Выбор внутри вида: линия эльфа, драконий предок, наследие тифлинга.</summary>
public sealed record LineageOption
{
    public required string Id { get; init; }
    public required string Name { get; init; }

    /// <summary>Короткая пометка рядом с названием в списке выбора, например тип урона предка.</summary>
    public string? Hint { get; init; }

    public required TraitOption Trait { get; init; }
    public DamageType? Resistance { get; init; }

    /// <summary>Скорость, если линия её меняет, как у лесного эльфа.</summary>
    public int? Speed { get; init; }
}

/// <summary>Навык, который вид даёт на выбор. Пустой список — любой навык.</summary>
public sealed record SkillChoice(string Source, Skill[] Options)
{
    public bool Offers(Skill skill) => Options.Length == 0 || Options.Contains(skill);
}

/// <summary>Вид персонажа по SRD 5.2.1.</summary>
public sealed record SpeciesOption
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Size { get; init; }
    public int Speed { get; init; } = 30;
    public required TraitOption[] Traits { get; init; }

    /// <summary>Как называется выбор линии у этого вида; null — выбора нет.</summary>
    public string? LineageLabel { get; init; }

    public LineageOption[] Lineages { get; init; } = [];
    public SkillChoice? SkillChoice { get; init; }
    public DamageType? Resistance { get; init; }

    /// <summary>Прибавка к максимуму хитов за каждый уровень, как Дварфийская выносливость.</summary>
    public int HitPointsPerLevel { get; init; }

    public bool GainsInspirationOnLongRest { get; init; }
}
