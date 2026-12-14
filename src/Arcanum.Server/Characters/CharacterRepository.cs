using Arcanum.Domain;
using Arcanum.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Arcanum.Server.Characters;

/// <summary>
/// Хранение агрегата Character: читается и сохраняется только целиком, со всеми собственными частями.
/// </summary>
public class CharacterRepository(AppDbContext db)
{
    /// <summary>Короткие карточки всех персонажей, по имени.</summary>
    public async Task<List<CharacterSummary>> GetAllAsync() =>
        await db.Characters.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CharacterSummary(c.Id, c.Name, c.CharacterClass, c.Level, c.UpdatedAt))
            .ToListAsync();

    /// <summary>Персонаж целиком; null, если такого нет. Части подгружаются сами: они собственные типы.</summary>
    public async Task<Character?> GetByIdAsync(Guid id)
    {
        // Без AsNoTracking: служебный столбец позиции виден только у отслеживаемых объектов.
        // Отдельный запрос на каждую коллекцию: одним запросом строки всех частей перемножились бы.
        var character = await db.Characters.AsSplitQuery().FirstOrDefaultAsync(c => c.Id == id);
        if (character is null) return null;

        character.Resources = InSavedOrder(character.Resources);
        character.Features = InSavedOrder(character.Features);
        character.Defenses = InSavedOrder(character.Defenses);
        character.Weapons = InSavedOrder(character.Weapons);
        character.Armor = InSavedOrder(character.Armor);
        character.Items = InSavedOrder(character.Items);
        character.SpecialActions = InSavedOrder(character.SpecialActions);
        character.ActiveEffects = InSavedOrder(character.ActiveEffects);
        character.Journal = InSavedOrder(character.Journal);
        character.Spellcasting?.SlotLevels.Sort((a, b) => a.Level.CompareTo(b.Level));

        // Отпустить объекты: дальше в этом же запросе персонажа могут сохранить заново.
        db.ChangeTracker.Clear();
        return character;
    }

    /// <summary>
    /// Сохранить персонажа целиком: старая версия удаляется вместе со всеми частями, новая
    /// записывается заново. Так не нужно выяснять, какой ресурс или защита изменились.
    /// Всё в одной транзакции: если запись не удалась, старая версия остаётся. true — если создан.
    /// </summary>
    public async Task<bool> SaveAsync(Character character)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        bool existed = await db.Characters.Where(c => c.Id == character.Id).ExecuteDeleteAsync() > 0;
        db.Characters.Add(character);
        RememberOrder(character.Resources);
        RememberOrder(character.Features);
        RememberOrder(character.Defenses);
        RememberOrder(character.Weapons);
        RememberOrder(character.Armor);
        RememberOrder(character.Items);
        RememberOrder(character.SpecialActions);
        RememberOrder(character.ActiveEffects);
        RememberOrder(character.Journal);
        await db.SaveChangesAsync();

        await transaction.CommitAsync();
        return !existed;
    }

    /// <summary>Удалить персонажа и все его части. false — если такого не было.</summary>
    public async Task<bool> DeleteAsync(Guid id) =>
        await db.Characters.Where(c => c.Id == id).ExecuteDeleteAsync() > 0;

    private void RememberOrder<T>(List<T> items) where T : class
    {
        for (int i = 0; i < items.Count; i++)
        {
            db.Entry(items[i]).Property(AppDbContext.PositionColumn).CurrentValue = i;
        }
    }

    private List<T> InSavedOrder<T>(List<T> items) where T : class =>
        items.OrderBy(item => db.Entry(item).Property<int>(AppDbContext.PositionColumn).CurrentValue).ToList();
}
