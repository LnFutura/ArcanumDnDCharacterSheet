namespace Arcanum.Domain;

/// <summary>
/// Короткая карточка персонажа для списка: без хитов, ресурсов и прочих частей.
/// Время правки нужно телефону, чтобы при синхронизации понять, чья копия новее.
/// </summary>
public record CharacterSummary(Guid Id, string Name, string CharacterClass, int Level, DateTime UpdatedAt);
