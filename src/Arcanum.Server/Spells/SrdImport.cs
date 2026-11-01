using System.Text.Json;
using Arcanum.Domain;
using Arcanum.Server.Data;

namespace Arcanum.Server.Spells;

/// <summary>
/// Загрузка справочника заклинаний SRD 5.2 (редакция 2024) из встроенного файла 5e-SRD-Spells.json
/// (репозиторий 5e-bits/5e-database). Выполняется при запуске, если записей SRD в базе ещё нет.
/// </summary>
public static class SrdImport
{
    private const string ResourceName = "Arcanum.Server.Srd.Spells.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    /// <summary>Добавить заклинания SRD, если их ещё нет. Возвращает, сколько добавлено.</summary>
    public static int ImportIfEmpty(AppDbContext db)
    {
        if (db.Spells.Any(s => s.Source == SpellSource.Srd)) return 0;

        var spells = Read();
        db.Spells.AddRange(spells);
        db.SaveChanges();
        return spells.Count;
    }

    /// <summary>Прочитать встроенный файл и превратить записи в заклинания домена.</summary>
    public static List<Spell> Read()
    {
        using var stream = typeof(SrdImport).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Встроенный файл справочника {ResourceName} не найден.");
        var records = JsonSerializer.Deserialize<List<SrdSpellRecord>>(stream, Options) ?? [];
        return records.Select(ToSpell).ToList();
    }

    // Прибавки, влияющие на числа листа: в файле SRD они есть только внутри текста описания.
    private static readonly Dictionary<string, Action<Spell>> Bonuses = new()
    {
        ["bless"] = spell => { spell.AttackDie = "d4"; spell.SaveDie = "d4"; },
        ["shield-of-faith"] = spell => spell.ArmorClassBonus = 2,
    };

    private static Spell ToSpell(SrdSpellRecord record)
    {
        var spell = FromRecord(record);
        if (Bonuses.TryGetValue(record.Index, out var applyBonus))
        {
            applyBonus(spell);
        }
        return spell;
    }

    private static Spell FromRecord(SrdSpellRecord record) => new()
    {
        // Постоянный Id из ключа: тот же, что у демо-персонажа и в телефоне.
        Id = Spell.SrdId(record.Index),
        Name = record.Name,
        Level = record.Level,
        School = record.School?.Name ?? "",
        CastingTime = record.CastingTime ?? "",
        Range = record.Range ?? "",
        Components = string.IsNullOrWhiteSpace(record.Material)
            ? string.Join(", ", record.Components)
            : $"{string.Join(", ", record.Components)} ({record.Material})",
        Duration = record.Duration ?? "",
        RequiresConcentration = record.Concentration,
        IsRitual = record.Ritual,
        Description = Describe(record),
        Source = SpellSource.Srd,
    };

    private static string Describe(SrdSpellRecord record) =>
        string.IsNullOrWhiteSpace(record.HigherLevel)
            ? record.Description
            : record.Description + "\n\nUsing a Higher-Level Spell Slot. " + record.HigherLevel;

    // Форма записи в файле SRD: берём только нужные поля, остальные игнорируются.
    private sealed record SrdSpellRecord(
        string Index,
        string Name,
        int Level,
        SrdName? School,
        string? CastingTime,
        string? Range,
        List<string> Components,
        string? Material,
        string? Duration,
        bool Concentration,
        bool Ritual,
        string Description,
        string? HigherLevel)
    {
        public List<string> Components { get; init; } = Components ?? [];
    }

    private sealed record SrdName(string Name);
}
