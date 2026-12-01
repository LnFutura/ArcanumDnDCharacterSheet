using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class PreparedSpellsTests
{
    private static readonly Spell Bless = TestCharacters.BlessSpell();
    private static readonly Spell CureWounds = TestCharacters.CureWoundsSpell();

    [Fact]
    public void WithoutLimit_EveryKnownSpellIsReady()
    {
        // Так было до появления отметок: существующие персонажи не должны потерять заклинания в бою.
        var paladin = TestCharacters.Paladin();

        Assert.False(paladin.Spellcasting!.TracksPrepared);
        Assert.True(paladin.IsPrepared(Bless));
        Assert.Null(paladin.CastError(Bless));
        Assert.False(paladin.IsPrepared(new Spell { Name = "Чужое", Level = 1 }));
    }

    [Fact]
    public void WithLimit_OnlyMarkedSpellsCanBeCast()
    {
        var paladin = TestCharacters.Paladin();
        Assert.Null(paladin.SetPreparedLimit(1));

        Assert.False(paladin.IsPrepared(Bless));
        Assert.Equal("Заклинание не подготовлено.", paladin.CastError(Bless));

        Assert.Null(paladin.SetPrepared(Bless, true));
        Assert.Null(paladin.SetPrepared(Bless, true));      // повтор не задваивает
        Assert.Equal([Bless.Id], paladin.Spellcasting!.PreparedSpellIds);
        Assert.Null(paladin.Cast(Bless));
        Assert.Empty(paladin.Validate());
    }

    [Fact]
    public void Limit_StopsExtraMarks()
    {
        var paladin = TestCharacters.Paladin();
        paladin.SetPreparedLimit(1);
        paladin.SetPrepared(Bless, true);

        Assert.Equal("Подготовлено уже 1 из 1: сначала снимите отметку с другого.", paladin.SetPrepared(CureWounds, true));

        Assert.Null(paladin.SetPrepared(Bless, false));
        Assert.Null(paladin.SetPrepared(CureWounds, true));
        Assert.Equal([CureWounds.Id], paladin.Spellcasting!.PreparedSpellIds);
    }

    [Fact]
    public void Limit_CannotDropBelowMarkedCount()
    {
        var paladin = TestCharacters.Paladin();
        paladin.SetPreparedLimit(2);
        paladin.SetPrepared(Bless, true);
        paladin.SetPrepared(CureWounds, true);

        Assert.NotNull(paladin.SetPreparedLimit(1));
        Assert.Equal(2, paladin.Spellcasting!.PreparedLimit);

        Assert.Null(paladin.SetPreparedLimit(0));       // выключить учёт можно всегда
        Assert.True(paladin.IsPrepared(Bless));
        Assert.NotNull(paladin.SetPreparedLimit(-1));
        Assert.NotNull(paladin.SetPreparedLimit(41));
    }

    [Fact]
    public void Cantrips_AreAlwaysReadyAndNeverMarked()
    {
        var paladin = TestCharacters.Paladin();
        var light = new Spell { Name = "Light", Level = 0, CastingTime = "Action" };
        paladin.LearnSpell(light);
        paladin.SetPreparedLimit(1);

        Assert.True(paladin.IsPrepared(light));
        Assert.Null(paladin.CastError(light));
        Assert.NotNull(paladin.SetPrepared(light, true));
        Assert.Empty(paladin.Spellcasting!.PreparedSpellIds);
    }

    [Fact]
    public void SpellGivenByFeature_IsAlwaysReadyAndOutsideLimit()
    {
        // Божественная кара у паладина всегда подготовлена и в лимит не входит.
        var aldric = DemoCharacters.Aldric();
        var smite = new Spell { Id = Spell.SrdId("divine-smite"), Name = "Divine Smite", Level = 1, CastingTime = "Bonus Action" };
        aldric.SetPreparedLimit(1);

        Assert.True(aldric.IsAlwaysPrepared(smite.Id));
        Assert.True(aldric.IsPrepared(smite));
        Assert.NotNull(aldric.SetPrepared(smite, true));
        Assert.Empty(aldric.Spellcasting!.PreparedSpellIds);
    }

    [Fact]
    public void Unmarking_EndsConcentrationOnThatSpell()
    {
        var paladin = TestCharacters.Paladin();
        paladin.SetPreparedLimit(2);
        paladin.SetPrepared(Bless, true);
        Assert.Null(paladin.Cast(Bless));
        Assert.True(paladin.Concentration.IsActive);

        Assert.Null(paladin.SetPrepared(Bless, false));

        Assert.False(paladin.Concentration.IsActive);
    }

    [Fact]
    public void ForgettingSpell_ClearsItsMark()
    {
        var paladin = TestCharacters.Paladin();
        paladin.SetPreparedLimit(2);
        paladin.SetPrepared(Bless, true);

        Assert.Null(paladin.ForgetSpell(Bless.Id));

        Assert.Empty(paladin.Spellcasting!.PreparedSpellIds);
        Assert.Empty(paladin.Validate());
    }

    [Fact]
    public void Marks_NeedKnownSpellAndSpellcasting()
    {
        var paladin = TestCharacters.Paladin();
        Assert.NotNull(paladin.SetPrepared(new Spell { Name = "Чужое", Level = 1 }, true));

        paladin.Spellcasting!.PreparedSpellIds.Add(Guid.NewGuid());
        Assert.NotEmpty(paladin.Validate());        // отметка на неизвестном заклинании не проходит проверку

        paladin.Spellcasting = null;
        Assert.NotNull(paladin.SetPrepared(Bless, true));
        Assert.False(paladin.IsPrepared(Bless));
    }

    [Fact]
    public void Duplicate_KeepsMarksAndLimit()
    {
        var paladin = TestCharacters.Paladin();
        paladin.SetPreparedLimit(3);
        paladin.SetPrepared(Bless, true);

        var copy = paladin.Duplicate(new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc));

        Assert.Equal(3, copy.Spellcasting!.PreparedLimit);
        Assert.Equal([Bless.Id], copy.Spellcasting.PreparedSpellIds);
    }
}
