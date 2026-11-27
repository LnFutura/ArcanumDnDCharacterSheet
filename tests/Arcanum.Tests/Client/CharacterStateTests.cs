using Arcanum.Client;
using Arcanum.Client.Storage;
using Arcanum.Domain;
using Arcanum.Tests.Server;

namespace Arcanum.Tests.Client;

public sealed class CharacterStateTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly ServerStorage _storage;
    private readonly FakeJsRuntime _js = new();
    private readonly CharacterState _state;

    public CharacterStateTests()
    {
        _storage = new ServerStorage(_factory.CreateClient());
        _state = NewState();
    }

    public void Dispose() => _factory.Dispose();

    private CharacterState NewState() => new(_storage, new ActiveCharacterMemory(_js));

    // Сохранить Алдрика, загрузить и выбрать его.
    private async Task LoadAldricAsync()
    {
        await _storage.SaveAsync(Aldric());
        await _state.LoadAsync();
        Assert.Null(await _state.SelectAsync(DemoCharacters.AldricId));
    }

    private static Character Aldric()
    {
        var aldric = DemoCharacters.Aldric();
        aldric.UpdatedAt = new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);
        return aldric;
    }

    [Fact]
    public async Task Load_ReadsWholeCharacterAndKnownSpellsThroughApi()
    {
        await LoadAldricAsync();

        var loaded = _state.Character!;
        Assert.Equal(DemoCharacters.AldricId, loaded.Id);
        Assert.Equal(18, loaded.ArmorClass);
        Assert.Equal(RechargeType.OneOnShortRest, loaded.Resources[0].Recharge);
        Assert.Equal(ActionKind.BonusAction, loaded.SpecialActions[1].Kind);
        Assert.Equal(6, _state.Spells.Count);
        Assert.Equal(ActionKind.BonusAction, _state.Spells[Spell.SrdId("divine-smite")].CastingAction);
        Assert.False(_state.IsLoading);
        Assert.Null(_state.LoadError);
    }

    [Fact]
    public async Task Load_WithoutCharactersLeavesNothing()
    {
        await _state.LoadAsync();

        Assert.Null(_state.Character);
        Assert.Null(_state.LoadError);
    }

    [Fact]
    public async Task Apply_NotifiesAndSavesToServer()
    {
        await LoadAldricAsync();
        int notified = 0;
        _state.Changed += () => notified++;

        _state.Apply(c => c.TakeDamage(10));
        await _state.WhenSaved;

        Assert.Equal(1, notified);
        var saved = await _storage.GetAsync(DemoCharacters.AldricId);
        Assert.Equal(42, saved!.HitPoints.Current);
        Assert.Equal(0, saved.HitPoints.Temp);
    }

    [Fact]
    public async Task Apply_RapidChangesAllReachServer()
    {
        await LoadAldricAsync();

        _state.Apply(c => c.TakeDamage(5));
        _state.Apply(c => c.TakeDamage(5));
        _state.Apply(c => c.TakeDamage(5));
        await _state.WhenSaved;

        var saved = await _storage.GetAsync(DemoCharacters.AldricId);
        Assert.Equal(37, saved!.HitPoints.Current);
    }

    [Fact]
    public async Task TryApply_ErrorChangesNothingAndDoesNotSave()
    {
        await LoadAldricAsync();
        var before = _state.Character!.UpdatedAt;
        int notified = 0;
        _state.Changed += () => notified++;

        var error = _state.TryApply(_ => "нельзя");

        Assert.Equal("нельзя", error);
        Assert.Equal(before, _state.Character.UpdatedAt);
        Assert.Equal(0, notified);
    }

    [Fact]
    public async Task TryApply_SuccessSavesTurnAndEffects()
    {
        await LoadAldricAsync();
        var shieldOfFaith = _state.Spells[Spell.SrdId("shield-of-faith")];

        Assert.Null(_state.TryApply(c => c.Cast(shieldOfFaith)));
        await _state.WhenSaved;

        var saved = await _storage.GetAsync(DemoCharacters.AldricId);
        Assert.Equal(20, saved!.ArmorClass);
        Assert.True(saved.Turn.BonusActionUsed);
        Assert.Equal(shieldOfFaith.Id, saved.Concentration.SpellId);
        Assert.Equal(2, saved.Spellcasting!.Slot(1)!.Current);
    }

    [Fact]
    public async Task Save_RejectedByServerSetsError()
    {
        await LoadAldricAsync();

        _state.Apply(c => c.Name = "");
        await _state.WhenSaved;

        Assert.NotNull(_state.SaveError);
    }

    [Fact]
    public async Task Load_WithoutRememberedChoiceLeavesNobodyActive()
    {
        await _storage.SaveAsync(Aldric());

        await _state.LoadAsync();

        Assert.True(_state.IsLoaded);
        Assert.Single(_state.Characters);
        Assert.Null(_state.Character);
    }

    [Fact]
    public async Task Select_IsRememberedForNextLaunch()
    {
        await LoadAldricAsync();

        var nextLaunch = NewState();
        await nextLaunch.LoadAsync();

        Assert.Equal(DemoCharacters.AldricId, nextLaunch.Character?.Id);
        Assert.Equal(6, nextLaunch.Spells.Count);
    }

    [Fact]
    public async Task Load_ForgetsChoiceOfDeletedCharacter()
    {
        _js.Storage["arcanum.activeCharacter"] = Guid.NewGuid().ToString();
        await _storage.SaveAsync(Aldric());

        await _state.LoadAsync();

        Assert.Null(_state.Character);
    }

    [Fact]
    public async Task Load_WorksWhenBrowserStorageIsForbidden()
    {
        _js.Fails = true;
        await _storage.SaveAsync(Aldric());

        await _state.LoadAsync();

        Assert.True(_state.IsLoaded);
        Assert.Null(_state.Character);
        Assert.Null(await _state.SelectAsync(DemoCharacters.AldricId));
        Assert.NotNull(_state.Character);
    }

    [Fact]
    public async Task Load_OrdersByLastPlayed()
    {
        foreach (var character in DemoCharacters.All(DateTime.UtcNow))
        {
            await _storage.SaveAsync(character);
        }

        await _state.LoadAsync();

        Assert.Equal("Сайрен Пепельный", _state.Characters[0].Name);
        Assert.Equal("Сэр Алдрик Вейн", _state.Characters[1].Name);
        Assert.Equal("Ива Лунный Шаг", _state.Characters[^1].Name);
    }

    [Fact]
    public async Task Create_SavesToServerAndMakesActive()
    {
        await LoadAldricAsync();
        int notified = 0;
        _state.Changed += () => notified++;

        var hero = NewHero();
        Assert.Null(await _state.CreateAsync(hero));

        Assert.Same(hero, _state.Character);
        Assert.Equal([hero.Id, DemoCharacters.AldricId], _state.Characters.Select(c => c.Id));
        Assert.Empty(_state.Spells);
        Assert.Equal(1, notified);

        // Новый персонаж есть на сервере и остаётся выбранным при следующем запуске.
        var later = NewState();
        await later.LoadAsync();
        Assert.Equal(hero.Id, later.Character!.Id);
        Assert.Equal("Солдат", later.Character.Background);
        Assert.Equal(2, later.Characters.Count);
    }

    [Fact]
    public async Task Create_RejectedByServerChangesNothing()
    {
        await LoadAldricAsync();
        var nameless = NewHero();
        nameless.Name = "";

        Assert.NotNull(await _state.CreateAsync(nameless));

        Assert.Equal(DemoCharacters.AldricId, _state.Character!.Id);
        Assert.Single(_state.Characters);
    }

    [Fact]
    public async Task Create_WorksBeforeListIsLoaded()
    {
        // Мастер создания можно открыть по прямой ссылке, не заходя на экран выбора.
        var hero = NewHero();

        Assert.Null(await _state.CreateAsync(hero));

        Assert.Same(hero, _state.Character);
        Assert.Equal(hero.Id.ToString(), _js.Storage["arcanum.activeCharacter"]);
    }

    private static Character NewHero()
    {
        var draft = new Arcanum.Domain.Creation.CharacterDraft { Name = "Тесса" };
        draft.ChooseClass("fighter");
        draft.ChooseBackground("soldier");
        draft.ChooseSpecies("human");
        Assert.Null(draft.FillQuick());
        return draft.Build(new DateTime(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task Duplicate_SavesCopyRightAfterOriginal()
    {
        foreach (var character in DemoCharacters.All(DateTime.UtcNow))
        {
            await _storage.SaveAsync(character);
        }
        await _state.LoadAsync();

        Assert.Null(await _state.DuplicateAsync(DemoCharacters.AldricId));

        var copy = _state.Characters[2];
        Assert.Equal("Сэр Алдрик Вейн (копия)", copy.Name);
        var saved = await _storage.GetAsync(copy.Id);
        Assert.Equal(18, saved!.ArmorClass);
        Assert.Equal(3, saved.SpecialActions.Count);
        Assert.Equal(6, (await _storage.GetAllAsync()).Count);
    }

    [Fact]
    public async Task Delete_RemovesEverywhereAndForgetsActive()
    {
        await LoadAldricAsync();

        Assert.Null(await _state.DeleteAsync(DemoCharacters.AldricId));

        Assert.Empty(_state.Characters);
        Assert.Null(_state.Character);
        Assert.Empty(_state.Spells);
        Assert.Empty(_js.Storage);
        Assert.Empty(await _storage.GetAllAsync());
    }

    [Fact]
    public async Task Delete_OfOtherCharacterKeepsActive()
    {
        foreach (var character in DemoCharacters.All(DateTime.UtcNow))
        {
            await _storage.SaveAsync(character);
        }
        await _state.LoadAsync();
        await _state.SelectAsync(DemoCharacters.AldricId);

        await _state.DeleteAsync(_state.Characters.First(c => c.Name == "Ива Лунный Шаг").Id);

        Assert.Equal(DemoCharacters.AldricId, _state.Character?.Id);
        Assert.Equal(4, _state.Characters.Count);
    }

    [Fact]
    public async Task Select_UnknownCharacterReturnsError()
    {
        await _state.LoadAsync();
        Assert.NotNull(await _state.SelectAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetSpell_UnknownIdReturnsNull()
    {
        Assert.Null(await _storage.GetSpellAsync(Guid.NewGuid()));
    }
}
