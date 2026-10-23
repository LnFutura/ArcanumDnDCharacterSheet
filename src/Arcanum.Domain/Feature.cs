namespace Arcanum.Domain;

/// <summary>Пассивная особенность: только справка, без счётчиков (тёмное зрение, аура защиты).</summary>
public class Feature
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
}
