using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class SpellbookTests
{
    private static Spell NewSpell(int level = 1) => new() { Name = "Тестовое", Level = level };

    [Fact]
    public void LearnSpell_AddsToKnown()
    {
        var paladin = TestCharacters.Paladin();
        var spell = NewSpell();

        Assert.Null(paladin.LearnSpell(spell));

        Assert.Contains(spell.Id, paladin.Spellcasting!.KnownSpellIds);
        Assert.Empty(paladin.Validate());
        Assert.Null(paladin.CastError(spell));
    }

    [Fact]
    public void LearnSpell_TwiceIsRejected()
    {
        var paladin = TestCharacters.Paladin();
        int before = paladin.Spellcasting!.KnownSpellIds.Count;

        Assert.NotNull(paladin.LearnSpell(TestCharacters.BlessSpell()));

        Assert.Equal(before, paladin.Spellcasting.KnownSpellIds.Count);
    }

    [Fact]
    public void LearnSpell_NeedsSpellcasting()
    {
        var fighter = TestCharacters.Paladin();
        fighter.Spellcasting = null;

        Assert.Equal("Персонаж не владеет колдовством.", fighter.LearnSpell(NewSpell()));
    }

    [Fact]
    public void StartSpellcasting_LetsNonCasterLearnCantrips()
    {
        // Воин-тифлинг знает заговоры от вида, хотя его класс заклинаний не даёт.
        var fighter = TestCharacters.Paladin();
        fighter.Spellcasting = null;
        fighter.Resources.Clear();
        var cantrip = NewSpell(level: 0);

        Assert.Null(fighter.StartSpellcasting(AbilityType.Charisma));
        Assert.Null(fighter.LearnSpell(cantrip));

        Assert.Equal(AbilityType.Charisma, fighter.Spellcasting!.Ability);
        Assert.Empty(fighter.Spellcasting.SlotLevels);
        Assert.Equal(14, fighter.SpellSaveDc);      // 8 + мастерство 3 + Харизма 3
        Assert.Null(fighter.CastError(cantrip));    // заговору ячейка не нужна
        Assert.Empty(fighter.Validate());
    }

    [Fact]
    public void StartSpellcasting_DoesNotReplaceExisting()
    {
        var paladin = TestCharacters.Paladin();

        Assert.NotNull(paladin.StartSpellcasting(AbilityType.Intelligence));

        Assert.Equal(AbilityType.Charisma, paladin.Spellcasting!.Ability);
        Assert.Equal(2, paladin.Spellcasting.SlotLevels.Count);
    }

    [Fact]
    public void ForgetSpell_RemovesFromKnown()
    {
        var paladin = TestCharacters.Paladin();

        Assert.Null(paladin.ForgetSpell(TestCharacters.CureWounds));

        Assert.DoesNotContain(TestCharacters.CureWounds, paladin.Spellcasting!.KnownSpellIds);
        Assert.Contains(TestCharacters.Bless, paladin.Spellcasting.KnownSpellIds);
        Assert.NotNull(paladin.ForgetSpell(TestCharacters.CureWounds));    // второй раз убирать нечего
    }

    [Fact]
    public void ForgetSpell_EndsConcentrationOnIt()
    {
        var paladin = TestCharacters.Paladin();
        Assert.Null(paladin.Cast(TestCharacters.BlessSpell()));
        Assert.True(paladin.Concentration.IsActive);

        Assert.Null(paladin.ForgetSpell(TestCharacters.Bless));

        Assert.False(paladin.Concentration.IsActive);
        Assert.DoesNotContain(paladin.ActiveEffects, e => e.IsConcentration);
        Assert.Empty(paladin.Validate());
    }

    [Fact]
    public void ForgetSpell_KeepsConcentrationOnAnotherSpell()
    {
        var paladin = TestCharacters.Paladin();
        Assert.Null(paladin.Cast(TestCharacters.BlessSpell()));

        Assert.Null(paladin.ForgetSpell(TestCharacters.CureWounds));

        Assert.True(paladin.Concentration.IsActive);
    }

    [Fact]
    public void ForgetSpell_NeededByFeatureIsRejected()
    {
        // Кара паладина раз за отдых накладывает Божественную кару без ячейки.
        var aldric = DemoCharacters.Aldric();
        var smite = Spell.SrdId("divine-smite");

        var error = aldric.ForgetSpell(smite);

        Assert.Equal("Это заклинание накладывает умение «Кара паладина»: убрать его нельзя.", error);
        Assert.Contains(smite, aldric.Spellcasting!.KnownSpellIds);
        Assert.Empty(aldric.Validate());
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, null)]   // ячеек 3 уровня и выше у паладина 5 уровня нет
    public void SlotFor_PicksWeakestSuitableSlots(int spellLevel, int? expected)
    {
        Assert.Equal(expected, TestCharacters.Paladin().Spellcasting!.SlotFor(spellLevel)?.Level);
    }

    [Fact]
    public void SlotFor_WarlockCastsEverythingWithPactSlots()
    {
        // У колдуна 5 уровня две ячейки 3 уровня: ими накладываются и заклинания 1 уровня.
        var warlock = new Spellcasting { SlotLevels = [new() { Level = 3, Current = 0, Max = 2 }] };

        Assert.Equal(3, warlock.SlotFor(1)!.Level);
        Assert.Equal(3, warlock.SlotFor(3)!.Level);
        Assert.Null(warlock.SlotFor(4));
    }
}
