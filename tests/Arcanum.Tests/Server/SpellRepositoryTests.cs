using Arcanum.Domain;
using Arcanum.Server.Data;
using Arcanum.Server.Spells;

namespace Arcanum.Tests.Server;

public class SpellRepositoryTests : IDisposable
{
    private readonly TestDatabase _database = new();

    public SpellRepositoryTests()
    {
        using var context = _database.CreateContext();
        SrdImport.ImportIfEmpty(context);
    }

    public void Dispose() => _database.Dispose();


    private static Spell Custom(string name = "Огненная стрела", int level = 1) =>
        new() { Name = name, Level = level, School = "Evocation", Source = SpellSource.Custom };

    [Fact]
    public async Task GetAll_ReturnsCatalogSortedByLevelThenName()
    {
        using var _ = TakeContext(out var repository);
        var spells = await repository.GetAllAsync();
        {
            Assert.Equal(339, spells.Count);
            Assert.Equal(spells.OrderBy(s => s.Level).ThenBy(s => s.Name).Select(s => s.Id), spells.Select(s => s.Id));
        }
    }

    [Fact]
    public async Task GetAll_SearchIgnoresCase()
    {
        using var _ = TakeContext(out var repository);
        var spells = await repository.GetAllAsync(search: "FIRE");
        {
            Assert.Contains(spells, s => s.Name == "Fireball");
            Assert.Contains(spells, s => s.Name == "Fire Bolt");
            Assert.All(spells, s => Assert.Contains("fire", s.Name, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public async Task GetAll_SearchIgnoresCaseOfRussianNames()
    {
        using var _ = TakeContext(out var repository);
        await repository.SaveAsync(new Spell { Name = "Ледяной шип", Level = 2 });

        Assert.Equal("Ледяной шип", (await repository.GetAllAsync(search: "ледяной")).Single().Name);
        Assert.Equal("Ледяной шип", (await repository.GetAllAsync(search: " ШИП ", level: 2)).Single().Name);
        Assert.Empty(await repository.GetAllAsync(search: "шип", level: 1));
    }

    [Fact]
    public async Task GetAll_FiltersByLevel()
    {
        using var _ = TakeContext(out var repository);
        var cantrips = await repository.GetAllAsync(level: 0);
        {
            Assert.Equal(27, cantrips.Count);
            Assert.All(cantrips, s => Assert.Equal(0, s.Level));
        }
    }

    [Fact]
    public async Task GetById_FindsOrReturnsNull()
    {
        using var _ = TakeContext(out var repository);
        {
            Assert.Equal("Bless", (await repository.GetByIdAsync(Spell.SrdId("bless")))!.Name);
            Assert.Null(await repository.GetByIdAsync(Guid.NewGuid()));
        }
    }

    [Fact]
    public async Task Save_CreatesNewSpell()
    {
        var spell = Custom();
        using (var _ = TakeContext(out var repository))
        {
            Assert.True(await repository.SaveAsync(spell));
        }
        using (var _ = TakeContext(out var repository))
        {
            Assert.Equal("Огненная стрела", (await repository.GetByIdAsync(spell.Id))!.Name);
        }
    }

    [Fact]
    public async Task Save_ReplacesExistingSpell()
    {
        var spell = Custom();
        using (var _ = TakeContext(out var repository))
        {
            await repository.SaveAsync(spell);
        }

        var edited = Custom(name: "Огненная стрела II", level: 2);
        edited.Id = spell.Id;
        using (var _ = TakeContext(out var repository))
        {
            Assert.False(await repository.SaveAsync(edited));
        }
        using (var _ = TakeContext(out var repository))
        {
            var loaded = await repository.GetByIdAsync(spell.Id);
            Assert.Equal("Огненная стрела II", loaded!.Name);
            Assert.Equal(2, loaded.Level);
        }
    }

    [Fact]
    public async Task Delete_RemovesOnlyExisting()
    {
        var spell = Custom();
        using (var _ = TakeContext(out var repository))
        {
            await repository.SaveAsync(spell);
        }
        using (var _ = TakeContext(out var repository))
        {
            Assert.True(await repository.DeleteAsync(spell.Id));
            Assert.False(await repository.DeleteAsync(spell.Id));
            Assert.Null(await repository.GetByIdAsync(spell.Id));
        }
    }

    [Fact]
    public async Task IsKnownByAnyCharacter_ChecksCharactersSpellLists()
    {
        using (var context = _database.CreateContext())
        {
            context.Characters.Add(DemoCharacters.Aldric());
            await context.SaveChangesAsync();
        }
        using (var _ = TakeContext(out var repository))
        {
            Assert.True(await repository.IsKnownByAnyCharacterAsync(Spell.SrdId("bless")));
            Assert.False(await repository.IsKnownByAnyCharacterAsync(Spell.SrdId("fireball")));
        }
    }

    // Каждый вызов — новое подключение к той же базе, как отдельный запрос к серверу.
    private AppDbContext TakeContext(out SpellRepository repository)
    {
        var context = _database.CreateContext();
        repository = new SpellRepository(context);
        return context;
    }
}
