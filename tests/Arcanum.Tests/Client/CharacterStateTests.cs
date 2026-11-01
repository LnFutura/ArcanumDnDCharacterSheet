using Arcanum.Client;
using Arcanum.Client.Storage;
using Arcanum.Domain;
using Arcanum.Tests.Server;

namespace Arcanum.Tests.Client;

public sealed class CharacterStateTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly ServerStorage _storage;
    private readonly CharacterState _state;

    public CharacterStateTests()
    {
        _storage = new ServerStorage(_factory.CreateClient());
        _state = new CharacterState(_storage);
    }

    public void Dispose() => _factory.Dispose();

    private static Character Aldric()
    {
        var aldric = DemoCharacters.Aldric();
        aldric.UpdatedAt = new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);
        return aldric;
    }

    [Fact]
    public async Task Load_ReadsWholeCharacterAndKnownSpellsThroughApi()
    {
        await _storage.SaveAsync(Aldric());

        await _state.LoadAsync();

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
        await _storage.SaveAsync(Aldric());
        await _state.LoadAsync();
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
        await _storage.SaveAsync(Aldric());
        await _state.LoadAsync();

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
        await _storage.SaveAsync(Aldric());
        await _state.LoadAsync();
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
        await _storage.SaveAsync(Aldric());
        await _state.LoadAsync();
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
        await _storage.SaveAsync(Aldric());
        await _state.LoadAsync();

        _state.Apply(c => c.Name = "");
        await _state.WhenSaved;

        Assert.NotNull(_state.SaveError);
    }

    [Fact]
    public async Task GetSpell_UnknownIdReturnsNull()
    {
        Assert.Null(await _storage.GetSpellAsync(Guid.NewGuid()));
    }
}
