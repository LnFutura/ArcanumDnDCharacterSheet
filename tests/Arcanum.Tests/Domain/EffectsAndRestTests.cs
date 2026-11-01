using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class EffectsAndRestTests
{
    private static Spell ShieldOfFaith() => new()
    {
        Name = "Shield of Faith", Level = 1, CastingTime = "Bonus Action", Duration = "up to 10 minutes",
        RequiresConcentration = true, ArmorClassBonus = 2,
    };

    private static Spell Bless() => new()
    {
        Name = "Bless", Level = 1, CastingTime = "Action", Duration = "up to 1 minute",
        RequiresConcentration = true, AttackDie = "d4", SaveDie = "d4",
    };

    private static Character Aldric(params Spell[] spells)
    {
        var aldric = DemoCharacters.Aldric();
        aldric.Spellcasting!.KnownSpellIds.AddRange(spells.Select(s => s.Id));
        return aldric;
    }

    private static SpecialAction ActionNamed(Character character, string name) =>
        character.SpecialActions.Single(a => a.Name == name);

    private static Resource ResourceNamed(Character character, string name) =>
        character.Resources.Single(r => r.Name == name);

    [Fact]
    public void Aldric_MatchesTheDesignAndIsValid()
    {
        var aldric = DemoCharacters.Aldric();

        Assert.Empty(aldric.Validate());
        Assert.Equal(18, aldric.ArmorClass);
        Assert.Equal(0, aldric.Initiative);
        Assert.Equal(3, aldric.ProficiencyBonus);
        Assert.Equal(14, aldric.SpellSaveDc);
        Assert.Equal(5, aldric.SavingThrow(AbilityType.Constitution));   // +2 и Аура защиты +3
        Assert.Equal(9, aldric.SavingThrow(AbilityType.Charisma));       // +3, мастерство +3, Аура +3
        Assert.All(aldric.Weapons, w => Assert.Equal(6, aldric.AttackBonus(w)));
        Assert.All(aldric.Weapons, w => Assert.Equal(3, aldric.DamageBonus(w)));
    }

    [Fact]
    public void ArmorClass_WithoutPartsIsTenPlusDexterity()
    {
        var character = new Character { Abilities = new Abilities { Dexterity = new() { Score = 16 } } };
        Assert.Equal(13, character.ArmorClass);
    }

    [Fact]
    public void SaveBonus_IsAtLeastOne()
    {
        var character = new Character { SaveBonusAbility = AbilityType.Charisma, Abilities = new Abilities { Charisma = new() { Score = 8 } } };
        Assert.Equal(1, character.SavingThrow(AbilityType.Strength));
    }

    [Fact]
    public void Cast_AddsEffectThatRaisesArmorClass()
    {
        var spell = ShieldOfFaith();
        var aldric = Aldric(spell);

        aldric.Cast(spell);

        Assert.Equal(20, aldric.ArmorClass);
        Assert.Equal(18, aldric.BaseArmorClass);
        var effect = Assert.Single(aldric.ActiveEffects);
        Assert.True(effect.IsConcentration);
        Assert.Equal(spell.Id, effect.SourceId);
        Assert.Equal(10, effect.DurationMinutes);
    }

    [Fact]
    public void Cast_NewConcentrationReplacesOldEffect()
    {
        var shield = ShieldOfFaith();
        var bless = Bless();
        var aldric = Aldric(shield, bless);
        aldric.Cast(shield);
        aldric.NewTurn();

        aldric.Cast(bless);

        Assert.Equal(18, aldric.ArmorClass);
        Assert.Equal(bless.Id, aldric.Concentration.SpellId);
        Assert.Equal("Bless", Assert.Single(aldric.ActiveEffects).Name);
        Assert.Equal("d4", aldric.AttackDie);
        Assert.Equal("d4", aldric.SaveDie);
    }

    [Fact]
    public void Cast_InstantSpellWithoutBonusLeavesNoEffect()
    {
        var spell = new Spell { Name = "Cure Wounds", Level = 1, CastingTime = "Action", Duration = "Instantaneous" };
        var aldric = Aldric(spell);

        aldric.Cast(spell);

        Assert.Empty(aldric.ActiveEffects);
    }

    [Fact]
    public void Cast_NonConcentrationSpellWithBonusDoesNotStackWithItself()
    {
        var spell = new Spell { Name = "Заслон", Level = 1, CastingTime = "Action", Duration = "8 hours", ArmorClassBonus = 1 };
        var aldric = Aldric(spell);

        aldric.Cast(spell);
        aldric.NewTurn();
        aldric.Cast(spell);

        Assert.Equal(19, aldric.ArmorClass);
        Assert.False(aldric.Concentration.IsActive);
    }

    [Fact]
    public void DropConcentration_RemovesItsEffects()
    {
        var spell = ShieldOfFaith();
        var aldric = Aldric(spell);
        aldric.Cast(spell);

        aldric.DropConcentration();

        Assert.False(aldric.Concentration.IsActive);
        Assert.Equal(18, aldric.ArmorClass);
    }

    [Fact]
    public void EndEffect_OfConcentrationStopsConcentration()
    {
        var spell = ShieldOfFaith();
        var aldric = Aldric(spell);
        aldric.Cast(spell);

        aldric.EndEffect(aldric.ActiveEffects[0].Id);

        Assert.False(aldric.Concentration.IsActive);
        Assert.Empty(aldric.ActiveEffects);
    }

    [Fact]
    public void SacredWeapon_RaisesMeleeAttackOnlyAndSpendsNoAction()
    {
        var aldric = DemoCharacters.Aldric();
        var sacred = ActionNamed(aldric, "Священное оружие");

        Assert.Null(aldric.UseSpecialAction(sacred));

        Assert.Equal(1, ResourceNamed(aldric, "Божественный канал").Current);
        Assert.False(aldric.Turn.ActionUsed);
        Assert.False(aldric.Turn.BonusActionUsed);
        Assert.Equal(9, aldric.AttackBonus(aldric.Weapons.Single(w => w.IsMelee)));
        Assert.Equal(6, aldric.AttackBonus(aldric.Weapons.Single(w => !w.IsMelee)));
    }

    [Fact]
    public void SpecialAction_EffectCannotBeStartedTwice()
    {
        var aldric = DemoCharacters.Aldric();
        var sacred = ActionNamed(aldric, "Священное оружие");
        aldric.UseSpecialAction(sacred);

        Assert.NotNull(aldric.UseSpecialAction(sacred));

        Assert.Equal(1, ResourceNamed(aldric, "Божественный канал").Current);
    }

    [Fact]
    public void ChannelDivinity_PoolIsSharedBetweenActions()
    {
        var aldric = DemoCharacters.Aldric();
        var pool = ResourceNamed(aldric, "Божественный канал");

        Assert.Null(aldric.UseSpecialAction(ActionNamed(aldric, "Священное оружие")));
        Assert.Null(aldric.UseSpecialAction(ActionNamed(aldric, "Божественное чувство")));
        Assert.Equal(0, pool.Current);
        Assert.True(aldric.Turn.BonusActionUsed);

        aldric.EndEffect(aldric.ActiveEffects[0].Id);
        var error = aldric.UseSpecialAction(ActionNamed(aldric, "Священное оружие"));
        Assert.Contains("Божественный канал", error);
    }

    [Fact]
    public void LayOnHands_HealsFromPoolAndSpendsBonusAction()
    {
        var aldric = DemoCharacters.Aldric();
        var layOnHands = ActionNamed(aldric, "Наложение рук");
        var pool = ResourceNamed(aldric, "Наложение рук");

        Assert.Null(aldric.UseSpecialAction(layOnHands, 5));

        Assert.Equal(52, aldric.HitPoints.Current);
        Assert.Equal(25, pool.Current);
        Assert.True(aldric.Turn.BonusActionUsed);
        Assert.Empty(aldric.ActiveEffects);
    }

    [Fact]
    public void LayOnHands_SpendsOnlyWhatIsNeeded()
    {
        var aldric = DemoCharacters.Aldric();
        var pool = ResourceNamed(aldric, "Наложение рук");

        aldric.UseSpecialAction(ActionNamed(aldric, "Наложение рук"), 30);

        Assert.Equal(58, aldric.HitPoints.Current);
        Assert.Equal(19, pool.Current);
    }

    [Fact]
    public void LayOnHands_NotAllowedAtFullHitPointsOrEmptyPool()
    {
        var aldric = DemoCharacters.Aldric();
        var layOnHands = ActionNamed(aldric, "Наложение рук");

        aldric.HitPoints.Current = 58;
        Assert.NotNull(aldric.SpecialActionError(layOnHands, 5));

        aldric.HitPoints.Current = 10;
        ResourceNamed(aldric, "Наложение рук").Current = 0;
        Assert.NotNull(aldric.SpecialActionError(layOnHands, 5));
    }

    [Fact]
    public void ShortRest_RestoresByRechargeType()
    {
        var aldric = DemoCharacters.Aldric();
        var channel = ResourceNamed(aldric, "Божественный канал");
        var smite = ResourceNamed(aldric, "Кара паладина");
        var breath = new Resource { Name = "Дыхание", Current = 0, Max = 3, Recharge = RechargeType.ShortRest };
        aldric.Resources.Add(breath);
        channel.Current = 0;
        smite.Current = 0;

        Assert.Null(aldric.ShortRest());

        Assert.Equal(1, channel.Current);
        Assert.Equal(3, breath.Current);
        Assert.Equal(0, smite.Current);
    }

    [Fact]
    public void ShortRest_EndsEffectsThatLastAnHourOrLess()
    {
        var shield = ShieldOfFaith();
        var aldric = Aldric(shield);
        aldric.Cast(shield);
        aldric.UseSpecialAction(ActionNamed(aldric, "Священное оружие"));
        aldric.ActiveEffects.Add(new() { Name = "Час", DurationMinutes = 60 });
        aldric.ActiveEffects.Add(new() { Name = "Восемь часов", DurationMinutes = 480 });
        aldric.ActiveEffects.Add(new() { Name = "Пока не снимут" });

        aldric.ShortRest();

        Assert.False(aldric.Concentration.IsActive);
        Assert.Equal(18, aldric.ArmorClass);
        Assert.Equal(["Восемь часов", "Пока не снимут"], aldric.ActiveEffects.Select(e => e.Name));
    }

    [Fact]
    public void ShortRest_KeepsLongConcentration()
    {
        var spell = new Spell { Name = "Долгая", Level = 1, CastingTime = "Action", Duration = "up to 8 hours", RequiresConcentration = true };
        var aldric = Aldric(spell);
        aldric.Cast(spell);

        aldric.ShortRest();

        Assert.True(aldric.Concentration.IsActive);
        Assert.Single(aldric.ActiveEffects);
    }

    [Fact]
    public void Rests_NeedAtLeastOneHitPoint()
    {
        var aldric = DemoCharacters.Aldric();
        aldric.HitPoints.Current = 0;
        aldric.HitPoints.Temp = 7;
        ResourceNamed(aldric, "Божественный канал").Current = 0;

        Assert.NotNull(aldric.ShortRest());
        Assert.NotNull(aldric.LongRest());

        Assert.Equal(0, aldric.HitPoints.Current);
        Assert.Equal(7, aldric.HitPoints.Temp);
        Assert.Equal(0, ResourceNamed(aldric, "Божественный канал").Current);
    }

    [Fact]
    public void LongRest_RestoresEverythingAndGivesInspiration()
    {
        var shield = ShieldOfFaith();
        var aldric = Aldric(shield);
        aldric.Cast(shield);
        aldric.UseSpecialAction(ActionNamed(aldric, "Наложение рук"), 3);
        aldric.HasHeroicInspiration = false;

        Assert.Null(aldric.LongRest());

        Assert.Equal(58, aldric.HitPoints.Current);
        Assert.Equal(0, aldric.HitPoints.Temp);
        Assert.Equal(4, aldric.Spellcasting!.Slot(1)!.Current);
        Assert.Equal(30, ResourceNamed(aldric, "Наложение рук").Current);
        Assert.Empty(aldric.ActiveEffects);
        Assert.False(aldric.Concentration.IsActive);
        Assert.False(aldric.Turn.BonusActionUsed);
        Assert.True(aldric.HasHeroicInspiration);
    }

    [Fact]
    public void LongRest_GivesNoInspirationWithoutTheTrait()
    {
        var character = TestCharacters.Paladin();

        character.LongRest();

        Assert.False(character.HasHeroicInspiration);
    }

    [Fact]
    public void Validate_ChecksNewParts()
    {
        var aldric = DemoCharacters.Aldric();
        aldric.AttacksPerAction = 0;
        aldric.ArmorParts.Add(new() { Name = " ", Value = 1 });
        aldric.Weapons.Add(new() { Name = "" });
        aldric.ActiveEffects.Add(new() { Name = "" });
        aldric.SpecialActions.Add(new() { Name = "Без запаса", ResourceId = Guid.NewGuid(), Cost = -1 });
        aldric.Resources.Add(new() { Name = "Чужое", FreeSpellId = Guid.NewGuid() });

        var errors = aldric.Validate();

        Assert.Contains(errors, e => e.Contains("Атак за действие"));
        Assert.Contains(errors, e => e.Contains("класса брони"));
        Assert.Contains(errors, e => e.Contains("У оружия"));
        Assert.Contains(errors, e => e.Contains("У эффекта"));
        Assert.Contains(errors, e => e.Contains("стоимость"));
        Assert.Contains(errors, e => e.Contains("ссылается на ресурс"));
        Assert.Contains(errors, e => e.Contains("накладывает заклинание"));
    }
}
