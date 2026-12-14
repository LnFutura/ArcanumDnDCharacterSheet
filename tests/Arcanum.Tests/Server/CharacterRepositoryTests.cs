using Arcanum.Domain;
using Arcanum.Server.Characters;
using Arcanum.Server.Data;

namespace Arcanum.Tests.Server;

public class CharacterRepositoryTests : IDisposable
{
    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    // Каждый вызов — новое подключение к той же базе, как отдельный запрос к серверу.
    private AppDbContext TakeContext(out CharacterRepository repository)
    {
        var context = _database.CreateContext();
        repository = new CharacterRepository(context);
        return context;
    }

    [Fact]
    public async Task Save_CreatesThenGetAllShowsSummary()
    {
        var aldric = DemoCharacters.Aldric();
        using (var _ = TakeContext(out var repository))
        {
            Assert.True(await repository.SaveAsync(aldric));
        }
        using (var _ = TakeContext(out var repository))
        {
            var summary = Assert.Single(await repository.GetAllAsync());
            Assert.Equal(new CharacterSummary(aldric.Id, "Сэр Алдрик Вейн", "Паладин", 6, aldric.UpdatedAt), summary);
        }
    }

    [Fact]
    public async Task Save_ReplacesWholeCharacterIncludingRemovedParts()
    {
        var aldric = DemoCharacters.Aldric();
        using (var _ = TakeContext(out var repository))
        {
            await repository.SaveAsync(aldric);
        }

        // На телефоне персонаж получил урон, потерял защиту от холода и одну особенность.
        aldric.TakeDamage(10);
        aldric.Defenses.RemoveAll(d => d.DamageType == DamageType.Cold);
        aldric.Features.RemoveAt(0);
        aldric.Resources[0].Use();
        using (var _ = TakeContext(out var repository))
        {
            Assert.False(await repository.SaveAsync(aldric));
        }

        using (var _ = TakeContext(out var repository))
        {
            var loaded = await repository.GetByIdAsync(aldric.Id);
            Assert.Equal(aldric.HitPoints.Current, loaded!.HitPoints.Current);
            Assert.Equal(2, loaded.Defenses.Count);
            Assert.Equal(3, loaded.Features.Count);
            Assert.Equal(1, loaded.Resources.Single(r => r.Name == "Божественный канал").Current);
        }
    }

    [Fact]
    public async Task GetById_UnknownIsNull()
    {
        using var _ = TakeContext(out var repository);
        Assert.Null(await repository.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Delete_RemovesOnlyExisting()
    {
        var aldric = DemoCharacters.Aldric();
        using (var _ = TakeContext(out var repository))
        {
            await repository.SaveAsync(aldric);
        }
        using (var _ = TakeContext(out var repository))
        {
            Assert.True(await repository.DeleteAsync(aldric.Id));
            Assert.False(await repository.DeleteAsync(aldric.Id));
            Assert.Empty(await repository.GetAllAsync());
        }
    }

    [Fact]
    public async Task Save_KeepsOrderOfResourcesFeaturesAndDefenses()
    {
        var aldric = DemoCharacters.Aldric();
        aldric.Resources.Reverse();
        aldric.Features.Reverse();
        aldric.Defenses.Reverse();
        using (var _ = TakeContext(out var repository))
        {
            await repository.SaveAsync(aldric);
        }

        using (var _ = TakeContext(out var repository))
        {
            var loaded = await repository.GetByIdAsync(aldric.Id);
            Assert.Equal(aldric.Resources.Select(r => r.Name), loaded!.Resources.Select(r => r.Name));
            Assert.Equal(aldric.Features.Select(f => f.Name), loaded.Features.Select(f => f.Name));
            Assert.Equal(aldric.Defenses.Select(d => d.DamageType), loaded.Defenses.Select(d => d.DamageType));
            Assert.Equal([1, 2], loaded.Spellcasting!.SlotLevels.Select(s => s.Level));
        }
    }

    [Fact]
    public async Task Gear_SurvivesSaveAndLoadInOrder()
    {
        var aldric = DemoCharacters.Aldric();
        aldric.SetUnarmoredDefense(AbilityType.Wisdom);
        aldric.Unequip(aldric.Weapons[1].Id);
        aldric.SaveCarried(new ArmorPiece { Name = "Кольцо защиты", Kind = ArmorKind.Bonus, ArmorClass = 1, RequiresAttunement = true });
        aldric.Attune(aldric.Armor[2].Id);
        aldric.SetCoins(2, 17, 8, 40);
        Assert.Empty(aldric.Validate());

        using (var _ = TakeContext(out var repository))
        {
            await repository.SaveAsync(aldric);
        }

        using (var _ = TakeContext(out var repository))
        {
            var loaded = await repository.GetByIdAsync(aldric.Id);

            Assert.Equal(AbilityType.Wisdom, loaded!.UnarmoredDefenseAbility);
            Assert.Equal(19, loaded.ArmorClass);
            Assert.Equal(
                aldric.Armor.Select(a => (a.Id, a.Name, a.Kind, a.ArmorClass, a.Dexterity, a.HasStealthDisadvantage, a.Weight, a.IsEquipped, a.RequiresAttunement, a.IsAttuned)),
                loaded.Armor.Select(a => (a.Id, a.Name, a.Kind, a.ArmorClass, a.Dexterity, a.HasStealthDisadvantage, a.Weight, a.IsEquipped, a.RequiresAttunement, a.IsAttuned)));
            Assert.Equal(
                aldric.Items.Select(i => (i.Id, i.Name, i.Category, i.Quantity, i.Weight, i.IsEquipped, i.Description)),
                loaded.Items.Select(i => (i.Id, i.Name, i.Category, i.Quantity, i.Weight, i.IsEquipped, i.Description)));
            Assert.Equal(
                aldric.Weapons.Select(w => (w.Id, w.Quantity, w.Weight, w.IsEquipped)),
                loaded.Weapons.Select(w => (w.Id, w.Quantity, w.Weight, w.IsEquipped)));
            Assert.Equal((2, 17, 8, 40), (loaded.Coins.Platinum, loaded.Coins.Gold, loaded.Coins.Silver, loaded.Coins.Copper));
            Assert.Equal(aldric.CarriedWeight, loaded.CarriedWeight);
            Assert.Equal(1, loaded.AttunedCount);

            // Убранная вещь исчезает и из базы, остальные остаются в прежнем порядке.
            loaded.RemoveCarried(loaded.Items[1].Id);
            await repository.SaveAsync(loaded);
        }

        using (var _ = TakeContext(out var repository))
        {
            var loaded = await repository.GetByIdAsync(aldric.Id);
            Assert.Equal(aldric.Items.Where((_, index) => index != 1).Select(i => i.Name), loaded!.Items.Select(i => i.Name));
        }
    }

    [Fact]
    public async Task Journal_SurvivesSaveAndLoadInOrder()
    {
        var created = new DateTime(2026, 12, 5, 19, 30, 0, DateTimeKind.Utc);
        var aldric = DemoCharacters.Aldric();
        aldric.SetProfile("Тени Барового", "Законно-добрый", "Высокий, светловолосый.", "Младший сын.\n\nУшёл в храм.");
        aldric.SaveJournalEntry(new JournalEntry { Title = "Вальгрен", Text = "Туман не уходит\nдаже днём.", Category = JournalCategory.Place }, created);
        aldric.SaveJournalEntry(new JournalEntry { Title = "", Text = "Арно должен нам 10 зм." }, created.AddDays(1));
        aldric.SaveJournalEntry(new JournalEntry { Title = "Вернуть серебряный символ", Category = JournalCategory.Quest }, created.AddDays(7));
        aldric.SetJournalPinned(aldric.Journal[2].Id, true);
        aldric.SaveJournalEntry(new JournalEntry { Id = aldric.Journal[0].Id, Title = "Вальгрен", Text = "Таверна «Синий фонарь».", Category = JournalCategory.Place }, created.AddDays(8));
        Assert.Empty(aldric.Validate());

        using (var _ = TakeContext(out var repository))
        {
            await repository.SaveAsync(aldric);
        }

        using (var _ = TakeContext(out var repository))
        {
            var loaded = await repository.GetByIdAsync(aldric.Id);

            Assert.Equal(("Тени Барового", "Законно-добрый", "Высокий, светловолосый.", "Младший сын.\n\nУшёл в храм."),
                (loaded!.Campaign, loaded.Alignment, loaded.Appearance, loaded.Biography));
            Assert.Equal(
                aldric.Journal.Select(e => (e.Id, e.Title, e.Text, e.Category, e.IsPinned, e.CreatedAt, e.UpdatedAt)),
                loaded.Journal.Select(e => (e.Id, e.Title, e.Text, e.Category, e.IsPinned, e.CreatedAt, e.UpdatedAt)));
            // Время записей читается как UTC, иначе «изменено вчера» на телефоне съехало бы на часы.
            Assert.All(loaded.Journal, e => Assert.Equal(DateTimeKind.Utc, e.CreatedAt.Kind));
            Assert.Equal(["Вернуть серебряный символ", "", "Вальгрен"], loaded.JournalEntries().Select(e => e.Title));
        }
    }
}
