using Arcanum.Domain;
using Arcanum.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Arcanum.Server.Spells;

/// <summary>
/// Доступ к таблице Spells. Правила доступа (SRD только для чтения) проверяют вызывающие, см. SpellEndpoints.
/// </summary>
public class SpellRepository(AppDbContext db)
{
    /// <summary>Все заклинания, по желанию с поиском по названию и фильтром по уровню.</summary>
    public async Task<List<Spell>> GetAllAsync(string? search = null, int? level = null)
    {
        IQueryable<Spell> query = db.Spells.AsNoTracking();
        if (level is not null)
        {
            query = query.Where(s => s.Level == level);
        }

        var spells = await query.OrderBy(s => s.Level).ThenBy(s => s.Name).ToListAsync();
        if (string.IsNullOrWhiteSpace(search)) return spells;

        // Название сравнивается уже в памяти: SQLite приводит к одному регистру только латиницу,
        // и своё заклинание «Ледяной шип» по запросу «ледяной» не нашлось бы. Справочник мал, это недорого.
        string term = search.Trim();
        return spells.Where(s => s.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>Одно заклинание по номеру; null, если такого нет.</summary>
    public async Task<Spell?> GetByIdAsync(Guid id) =>
        await db.Spells.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);

    /// <summary>Заклинания с указанными номерами, словарём «номер → заклинание». Каких нет — тех нет в словаре.</summary>
    public async Task<Dictionary<Guid, Spell>> GetByIdsAsync(IEnumerable<Guid> ids)
    {
        var wanted = ids.Distinct().ToList();
        return await db.Spells.AsNoTracking().Where(s => wanted.Contains(s.Id)).ToDictionaryAsync(s => s.Id);
    }

    /// <summary>Создать заклинание или заменить существующее с тем же номером. true — если создано.</summary>
    public async Task<bool> SaveAsync(Spell spell)
    {
        var existing = await db.Spells.FindAsync(spell.Id);
        if (existing is null)
        {
            db.Spells.Add(spell);
            await db.SaveChangesAsync();
            return true;
        }

        db.Entry(existing).CurrentValues.SetValues(spell);
        await db.SaveChangesAsync();
        return false;
    }

    /// <summary>Удалить заклинание. false — если такого не было.</summary>
    public async Task<bool> DeleteAsync(Guid id) =>
        await db.Spells.Where(s => s.Id == id).ExecuteDeleteAsync() > 0;

    /// <summary>
    /// Знает ли заклинание хоть один персонаж. Такое заклинание удалять нельзя: персонаж хранится
    /// и в телефоне, и при синхронизации вернул бы ссылку на исчезнувшую карточку.
    /// </summary>
    public async Task<bool> IsKnownByAnyCharacterAsync(Guid id) =>
        await db.Characters.AnyAsync(c => c.Spellcasting != null && c.Spellcasting.KnownSpellIds.Contains(id));
}
