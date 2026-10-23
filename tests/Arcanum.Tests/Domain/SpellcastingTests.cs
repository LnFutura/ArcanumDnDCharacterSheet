using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class SpellcastingTests
{
    [Fact]
    public void SpendSlot_ReducesByOneNotBelowZero()
    {
        var casting = TestCharacters.Paladin().Spellcasting!;
        Assert.True(casting.SpendSlot(1));
        Assert.Equal(3, casting.Slot(1)!.Current);

        for (int i = 0; i < 5; i++) casting.SpendSlot(1);
        Assert.Equal(0, casting.Slot(1)!.Current);
        Assert.False(casting.SpendSlot(1));
    }

    [Fact]
    public void SpendSlot_UnknownLevelReturnsFalse()
    {
        var casting = TestCharacters.Paladin().Spellcasting!;
        Assert.False(casting.SpendSlot(5));
    }

    [Fact]
    public void RestoreSlot_NotAboveMax()
    {
        var casting = TestCharacters.Paladin().Spellcasting!;
        casting.SpendSlot(1);
        casting.RestoreSlot(1);
        casting.RestoreSlot(1);
        Assert.Equal(4, casting.Slot(1)!.Current);
    }

    [Fact]
    public void Cast_LeveledSpellSpendsSlotOfItsLevel()
    {
        var paladin = TestCharacters.Paladin();
        Assert.Null(paladin.Cast(TestCharacters.CureWoundsSpell()));
        Assert.Equal(3, paladin.Spellcasting!.Slot(1)!.Current);
    }

    [Fact]
    public void Cast_HigherSlotIsAllowed()
    {
        var paladin = TestCharacters.Paladin();
        Assert.Null(paladin.Cast(TestCharacters.CureWoundsSpell(), slotLevel: 2));
        Assert.Equal(4, paladin.Spellcasting!.Slot(1)!.Current);
        Assert.Equal(1, paladin.Spellcasting.Slot(2)!.Current);
    }

    [Fact]
    public void Cast_LowerSlotIsRejected()
    {
        var paladin = TestCharacters.Paladin();
        var spell = TestCharacters.CureWoundsSpell();
        spell.Level = 2;
        Assert.NotNull(paladin.Cast(spell, slotLevel: 1));
        Assert.Equal(4, paladin.Spellcasting!.Slot(1)!.Current);
    }

    [Fact]
    public void Cast_WithoutFreeSlotIsRejected()
    {
        var paladin = TestCharacters.Paladin();
        paladin.Spellcasting!.Slot(1)!.Current = 0;
        Assert.NotNull(paladin.Cast(TestCharacters.CureWoundsSpell(), slotLevel: 1));
    }

    [Fact]
    public void Cast_CantripSpendsNothing()
    {
        var paladin = TestCharacters.Paladin();
        var cantrip = new Spell { Name = "Свет", Level = 0 };
        paladin.Spellcasting!.KnownSpellIds.Add(cantrip.Id);

        Assert.Null(paladin.Cast(cantrip));
        Assert.All(paladin.Spellcasting.SlotLevels, s => Assert.Equal(s.Max, s.Current));
    }

    [Fact]
    public void Cast_ConcentrationSpellStartsConcentration()
    {
        var paladin = TestCharacters.Paladin();
        Assert.Null(paladin.Cast(TestCharacters.BlessSpell()));
        Assert.True(paladin.Concentration.IsActive);
        Assert.Equal(TestCharacters.Bless, paladin.Concentration.SpellId);
    }

    [Fact]
    public void Cast_SpellWithoutConcentrationKeepsCurrentOne()
    {
        var paladin = TestCharacters.Paladin();
        paladin.Cast(TestCharacters.BlessSpell());
        paladin.Cast(TestCharacters.CureWoundsSpell());
        Assert.Equal(TestCharacters.Bless, paladin.Concentration.SpellId);
    }

    [Fact]
    public void Cast_UnknownSpellIsRejected()
    {
        var paladin = TestCharacters.Paladin();
        var stranger = new Spell { Name = "Fireball", Level = 3 };
        Assert.NotNull(paladin.Cast(stranger));
    }

    [Fact]
    public void Cast_NonCasterIsRejected()
    {
        var fighter = TestCharacters.Paladin();
        fighter.Spellcasting = null;
        Assert.NotNull(fighter.Cast(TestCharacters.BlessSpell()));
    }
}
