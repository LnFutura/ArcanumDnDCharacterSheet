using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class TurnAndCastTests
{
    private static Spell MakeSpell(string castingTime, int level = 1, bool concentration = false, string duration = "Instantaneous") => new()
    {
        Name = castingTime,
        Level = level,
        CastingTime = castingTime,
        RequiresConcentration = concentration,
        Duration = duration,
    };

    private static Character Caster(params Spell[] spells)
    {
        var character = TestCharacters.Paladin();
        character.Spellcasting!.KnownSpellIds.AddRange(spells.Select(s => s.Id));
        return character;
    }

    [Theory]
    [InlineData("Action", ActionKind.Action)]
    [InlineData("Bonus Action", ActionKind.BonusAction)]
    [InlineData("Bonus Action, which you take immediately after hitting a target", ActionKind.BonusAction)]
    [InlineData("Reaction, which you take when you see a creature casting a spell", ActionKind.Reaction)]
    [InlineData("1 minute", null)]
    [InlineData("8 hours", null)]
    [InlineData("", null)]
    public void CastingAction_ComesFromCastingTime(string castingTime, ActionKind? expected)
    {
        Assert.Equal(expected, MakeSpell(castingTime).CastingAction);
    }

    [Theory]
    [InlineData("Instantaneous", 0)]
    [InlineData("1 round", 0)]
    [InlineData("up to 6 rounds", 0)]
    [InlineData("up to 1 minute", 1)]
    [InlineData("Up to 1 minute", 1)]
    [InlineData("Concentration up to 10 minutes", 10)]
    [InlineData("1 hour", 60)]
    [InlineData("up to 8 hours", 480)]
    [InlineData("1 day", 1440)]
    [InlineData("Until dispelled", null)]
    [InlineData("Special", null)]
    [InlineData("", null)]
    public void DurationMinutes_ComesFromDurationText(string duration, int? minutes)
    {
        Assert.Equal(minutes, MakeSpell("Action", duration: duration).DurationMinutes);
    }

    [Fact]
    public void Cast_SpendsActionOfItsKind()
    {
        var action = MakeSpell("Action");
        var character = Caster(action);

        Assert.Null(character.Cast(action));

        Assert.True(character.Turn.ActionUsed);
        Assert.False(character.Turn.BonusActionUsed);
        Assert.NotNull(character.Cast(action));
    }

    [Fact]
    public void Cast_OnlyOneSlotPerTurn()
    {
        var action = MakeSpell("Action");
        var bonus = MakeSpell("Bonus Action");
        var character = Caster(action, bonus);

        Assert.Null(character.Cast(action));
        var error = character.Cast(bonus);

        Assert.Contains("одну ячейку", error);
        Assert.Equal(3, character.Spellcasting!.Slot(1)!.Current);
        Assert.False(character.Turn.BonusActionUsed);
    }

    [Fact]
    public void Cast_SlotLimitResetsOnNewTurn()
    {
        var action = MakeSpell("Action");
        var bonus = MakeSpell("Bonus Action");
        var character = Caster(action, bonus);
        character.Cast(action);

        character.NewTurn();

        Assert.Null(character.Cast(bonus));
    }

    [Fact]
    public void Cast_CantripIsAllowedAfterSlot()
    {
        var action = MakeSpell("Action");
        var cantrip = MakeSpell("Bonus Action", level: 0);
        var character = Caster(action, cantrip);
        character.Cast(action);

        Assert.Null(character.Cast(cantrip));
    }

    [Fact]
    public void Cast_ReactionIgnoresSlotLimit()
    {
        var action = MakeSpell("Action");
        var reaction = MakeSpell("Reaction");
        var character = Caster(action, reaction);

        // Реакция после ячейки своего хода: обычно это уже чужой ход.
        Assert.Null(character.Cast(action));
        Assert.Null(character.Cast(reaction));

        // И сама реакция не расходует ячейку следующего своего хода.
        character.NewTurn();
        Assert.Null(character.Cast(reaction));
        Assert.False(character.Turn.SlotSpent);
        Assert.Null(character.Cast(action));
    }

    [Fact]
    public void Cast_LongCastingSpellSpendsNoAction()
    {
        var ritual = MakeSpell("1 minute");
        var character = Caster(ritual);

        Assert.Null(character.Cast(ritual));

        Assert.False(character.Turn.ActionUsed);
        Assert.False(character.Turn.SlotSpent);
    }

    [Fact]
    public void Cast_FreeUsesChargeInsteadOfSlot()
    {
        var smite = MakeSpell("Bonus Action, which you take immediately after hitting a target");
        var character = Caster(smite);
        var charge = new Resource { Name = "Кара паладина", Current = 1, Max = 1, Recharge = RechargeType.LongRest, FreeSpellId = smite.Id };
        character.Resources.Add(charge);

        Assert.Same(charge, character.FreeCastFor(smite));
        Assert.Null(character.Cast(smite, useFreeCast: true));

        Assert.Equal(0, charge.Current);
        Assert.Equal(4, character.Spellcasting!.Slot(1)!.Current);
        Assert.False(character.Turn.SlotSpent);
        Assert.True(character.Turn.BonusActionUsed);
        Assert.Null(character.FreeCastFor(smite));

        character.NewTurn();
        Assert.NotNull(character.Cast(smite, useFreeCast: true));
    }

    [Fact]
    public void Cast_FreeIsAllowedAfterSlotInSameTurn()
    {
        var action = MakeSpell("Action");
        var smite = MakeSpell("Bonus Action");
        var character = Caster(action, smite);
        character.Resources.Add(new Resource { Name = "Кара", Current = 1, Max = 1, FreeSpellId = smite.Id });
        character.Cast(action);

        Assert.Null(character.Cast(smite, useFreeCast: true));
    }

    [Fact]
    public void AvailableSlotLevels_SkipsLowerAndEmptyLevels()
    {
        var character = TestCharacters.Paladin();
        character.Spellcasting!.Slot(1)!.Current = 0;

        Assert.Equal([2], character.AvailableSlotLevels(MakeSpell("Action")));

        character.Spellcasting.Slot(1)!.Current = 4;
        Assert.Equal([1, 2], character.AvailableSlotLevels(MakeSpell("Action")));
        Assert.Equal([2], character.AvailableSlotLevels(MakeSpell("Action", level: 2)));
        Assert.Empty(new Character().AvailableSlotLevels(MakeSpell("Action")));
    }

    [Fact]
    public void CastError_ChangesNothing()
    {
        var spell = MakeSpell("Action", concentration: true);
        var character = Caster(spell);

        Assert.Null(character.CastError(spell));

        Assert.Equal(4, character.Spellcasting!.Slot(1)!.Current);
        Assert.False(character.Turn.ActionUsed);
        Assert.False(character.Concentration.IsActive);
    }

    [Fact]
    public void Unconscious_CannotAct()
    {
        var spell = MakeSpell("Action");
        var character = Caster(spell);
        var action = new SpecialAction { Name = "Чувство" };
        character.SpecialActions.Add(action);
        character.HitPoints.Current = 0;

        Assert.NotNull(character.Cast(spell));
        Assert.NotNull(character.Attack());
        Assert.NotNull(character.UseSpecialAction(action));
        Assert.False(character.Turn.ActionUsed);
    }

    [Fact]
    public void Attack_SpendsActionOnce()
    {
        var character = TestCharacters.Paladin();

        Assert.Null(character.Attack());
        Assert.NotNull(character.Attack());
        Assert.Null(character.Attack(ActionKind.Reaction));
        Assert.NotNull(character.Attack(ActionKind.Reaction));
    }

    [Fact]
    public void Turn_ToggleMarksManually()
    {
        var turn = new TurnState();

        turn.Toggle(ActionKind.BonusAction);
        Assert.True(turn.IsUsed(ActionKind.BonusAction));
        turn.Toggle(ActionKind.BonusAction);
        Assert.False(turn.IsUsed(ActionKind.BonusAction));
    }

    [Fact]
    public void NewTurn_ResetsEverything()
    {
        var character = TestCharacters.Paladin();
        character.Turn.Use(ActionKind.Action);
        character.Turn.Use(ActionKind.BonusAction);
        character.Turn.Use(ActionKind.Reaction);
        character.Turn.SlotSpent = true;

        character.NewTurn();

        Assert.False(character.Turn.ActionUsed);
        Assert.False(character.Turn.BonusActionUsed);
        Assert.False(character.Turn.ReactionUsed);
        Assert.False(character.Turn.SlotSpent);
    }
}
