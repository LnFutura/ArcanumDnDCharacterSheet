using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class CharacterEditingTests
{
    [Fact]
    public void Rename_RejectsBlankAndTrims()
    {
        var paladin = TestCharacters.Paladin();

        Assert.NotNull(paladin.Rename("  "));
        Assert.Equal("Тестовый Паладин", paladin.Name);

        Assert.Null(paladin.Rename("  Тесса  "));
        Assert.Equal("Тесса", paladin.Name);
    }

    [Fact]
    public void SetOrigin_TrimsAndDropsEmptySubclass()
    {
        var paladin = TestCharacters.Paladin();

        paladin.SetOrigin(" Эльф ", " Следопыт ", "  ");

        Assert.Equal("Эльф", paladin.Species);
        Assert.Equal("Следопыт", paladin.CharacterClass);
        Assert.Null(paladin.Subclass);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(35, true)]
    [InlineData(120, true)]
    [InlineData(-5, false)]
    [InlineData(125, false)]
    public void SetSpeed_StaysInRange(int feet, bool accepted)
    {
        var paladin = TestCharacters.Paladin();

        Assert.Equal(accepted, paladin.SetSpeed(feet) is null);
        Assert.Equal(accepted ? feet : 30, paladin.Speed);
    }

    [Fact]
    public void AttacksAndHitDie_AcceptOnlyRuleValues()
    {
        var paladin = TestCharacters.Paladin();

        Assert.Null(paladin.SetAttacksPerAction(2));
        Assert.NotNull(paladin.SetAttacksPerAction(0));
        Assert.NotNull(paladin.SetAttacksPerAction(5));
        Assert.Equal(2, paladin.AttacksPerAction);

        Assert.Null(paladin.SetHitDie(12));
        Assert.NotNull(paladin.SetHitDie(7));
        Assert.Equal(12, paladin.HitDie);
    }

    [Fact]
    public void SetLevel_ChangesProficiencyBonus()
    {
        var paladin = TestCharacters.Paladin();     // 5 уровень, мастерство +3

        Assert.Null(paladin.SetLevel(9));
        Assert.Equal(4, paladin.ProficiencyBonus);
        Assert.Equal(15, paladin.SpellSaveDc);      // 8 + мастерство 4 + Харизма 3: сложность следует за мастерством

        Assert.NotNull(paladin.SetLevel(0));
        Assert.NotNull(paladin.SetLevel(21));
        Assert.Equal(9, paladin.Level);
    }

    [Fact]
    public void FixedHitPointsPerLevel_IsDieAverageRoundedUpPlusConstitution()
    {
        var paladin = TestCharacters.Paladin();     // к10, Телосложение 14 (+2)
        Assert.Equal(8, paladin.FixedHitPointsPerLevel);

        paladin.SetHitDie(6);
        paladin.SetAbilityScore(AbilityType.Constitution, 6);   // −2
        Assert.Equal(2, paladin.FixedHitPointsPerLevel);        // 4 − 2

        paladin.SetAbilityScore(AbilityType.Constitution, 1);   // −5
        Assert.Equal(1, paladin.FixedHitPointsPerLevel);        // меньше одного хита уровень не даёт
    }

    [Fact]
    public void SetMaxHitPoints_GainGoesToCurrentToo()
    {
        var paladin = TestCharacters.Paladin();     // 44 из 44
        paladin.TakeDamage(10);                     // 34 из 44

        Assert.Null(paladin.SetMaxHitPoints(52));

        Assert.Equal(52, paladin.HitPoints.Max);
        Assert.Equal(42, paladin.HitPoints.Current);    // новый уровень не добавляет ран
    }

    [Fact]
    public void SetMaxHitPoints_LoweringOnlyCapsCurrent()
    {
        var paladin = TestCharacters.Paladin();     // 44 из 44

        Assert.Null(paladin.SetMaxHitPoints(30));
        Assert.Equal(30, paladin.HitPoints.Current);

        paladin.TakeDamage(20);                     // 10 из 30
        Assert.Null(paladin.SetMaxHitPoints(25));
        Assert.Equal(10, paladin.HitPoints.Current);    // раненого уменьшение максимума не ранит сильнее

        Assert.NotNull(paladin.SetMaxHitPoints(0));
        Assert.Equal(25, paladin.HitPoints.Max);
        Assert.Empty(paladin.Validate());
    }

    [Fact]
    public void AbilityScore_ChangesEverythingDerivedFromIt()
    {
        var paladin = TestCharacters.Paladin();     // Харизма 16
        paladin.SkillProficiencies = [Skill.Persuasion];

        Assert.Null(paladin.SetAbilityScore(AbilityType.Charisma, 18));

        Assert.Equal(15, paladin.SpellSaveDc);
        Assert.Equal(7, paladin.SkillBonus(Skill.Persuasion));
        Assert.Equal(7, paladin.SavingThrow(AbilityType.Charisma));

        Assert.NotNull(paladin.SetAbilityScore(AbilityType.Charisma, 0));
        Assert.NotNull(paladin.SetAbilityScore(AbilityType.Charisma, 31));
        Assert.Equal(18, paladin.Abilities.Charisma.Score);
    }

    [Fact]
    public void SaveProficiencyAndBonus_AreEditable()
    {
        var paladin = TestCharacters.Paladin();     // Сила 18 (+4) без владения

        paladin.SetSaveProficiency(AbilityType.Strength, true);
        Assert.Equal(7, paladin.SavingThrow(AbilityType.Strength));

        paladin.SetSaveBonusAbility(AbilityType.Charisma);      // +3 ко всем, как Аура защиты
        Assert.Equal(10, paladin.SavingThrow(AbilityType.Strength));

        paladin.SetSaveBonusAbility(null);
        paladin.SetSaveProficiency(AbilityType.Strength, false);
        Assert.Equal(4, paladin.SavingThrow(AbilityType.Strength));
    }

    [Fact]
    public void SkillProficiency_TakesExpertiseAwayWithIt()
    {
        var paladin = TestCharacters.Paladin();

        paladin.SetSkillExpertise(Skill.Stealth, true);     // компетентность отмечает и владение
        Assert.True(paladin.IsProficient(Skill.Stealth));
        Assert.True(paladin.HasExpertise(Skill.Stealth));

        paladin.SetSkillExpertise(Skill.Stealth, true);     // повтор ничего не задваивает
        paladin.SetSkillProficiency(Skill.Stealth, true);
        Assert.Single(paladin.SkillProficiencies);
        Assert.Single(paladin.SkillExpertise);

        paladin.SetSkillProficiency(Skill.Stealth, false);
        Assert.False(paladin.IsProficient(Skill.Stealth));
        Assert.Empty(paladin.SkillExpertise);
        Assert.Empty(paladin.Validate());

        paladin.SetSkillProficiency(Skill.Arcana, true);
        paladin.SetSkillExpertise(Skill.Arcana, false);     // снять компетентность можно, оставив владение
        Assert.True(paladin.IsProficient(Skill.Arcana));
    }

    [Fact]
    public void Proficiencies_RejectBlankAndDuplicates()
    {
        var paladin = TestCharacters.Paladin();

        Assert.Null(paladin.AddLanguage(" Эльфийский "));
        Assert.NotNull(paladin.AddLanguage("эльфийский"));      // тот же язык другим регистром
        Assert.NotNull(paladin.AddLanguage("  "));
        Assert.Equal(["Эльфийский"], paladin.Languages);

        Assert.Null(paladin.AddTool("Воровские инструменты"));
        Assert.Null(paladin.AddWeaponMastery("Длинный меч"));
        paladin.RemoveLanguage("Эльфийский");
        paladin.RemoveTool("нет такого");

        Assert.Empty(paladin.Languages);
        Assert.Equal(["Воровские инструменты"], paladin.ToolProficiencies);
        Assert.Equal(["Длинный меч"], paladin.WeaponMasteries);
        Assert.Empty(paladin.Validate());
    }

    [Fact]
    public void Features_CanBeAddedChangedAndRemoved()
    {
        var paladin = TestCharacters.Paladin();     // одна особенность: Тёмное зрение

        Assert.NotNull(paladin.AddFeature(" ", "текст"));
        Assert.Null(paladin.AddFeature(" Аура защиты ", " +3 к спасброскам "));
        var aura = paladin.Features[^1];
        Assert.Equal(("Аура защиты", "+3 к спасброскам"), (aura.Name, aura.Description));

        Assert.Null(paladin.UpdateFeature(aura.Id, "Аура", ""));
        Assert.NotNull(paladin.UpdateFeature(aura.Id, "", "текст"));
        Assert.NotNull(paladin.UpdateFeature(Guid.NewGuid(), "Имя", ""));
        Assert.Equal(("Аура", ""), (aura.Name, aura.Description));

        paladin.RemoveFeature(aura.Id);
        Assert.Single(paladin.Features);
    }

    [Fact]
    public void ClassAbility_BecomesActionWithItsOwnSupply()
    {
        var fighter = TestCharacters.Paladin();
        fighter.Resources.Clear();

        Assert.Null(fighter.AddClassAbility(" Второе дыхание ", "Восстановите 1к10 + уровень хитов.", ActionKind.BonusAction, 2, RechargeType.OneOnShortRest, isHealing: false));

        var action = fighter.SpecialActions.Single();
        var resource = fighter.Resources.Single();
        Assert.Equal("Второе дыхание", action.Name);
        Assert.Equal(ActionKind.BonusAction, action.Kind);
        Assert.Equal(resource.Id, action.ResourceId);
        Assert.Equal((2, 2, RechargeType.OneOnShortRest), (resource.Current, resource.Max, resource.Recharge));
        Assert.Empty(fighter.Validate());

        // Умение сразу работает на экране «Бой»: тратит действие и заряд.
        Assert.Null(fighter.UseSpecialAction(action));
        Assert.Equal(1, resource.Current);
        Assert.True(fighter.Turn.IsUsed(ActionKind.BonusAction));
    }

    [Fact]
    public void HealingAbility_SpendsItsPool()
    {
        var paladin = TestCharacters.Paladin();
        paladin.Resources.Clear();
        paladin.TakeDamage(20);

        Assert.NotNull(paladin.AddClassAbility("Наложение рук", "", ActionKind.BonusAction, 0, RechargeType.LongRest, isHealing: true));
        Assert.Null(paladin.AddClassAbility("Наложение рук", "", ActionKind.BonusAction, 25, RechargeType.LongRest, isHealing: true));

        var action = paladin.SpecialActions.Single();
        Assert.True(action.IsHealing);
        Assert.Null(paladin.UseSpecialAction(action, 8));
        Assert.Equal(32, paladin.HitPoints.Current);
        Assert.Equal(17, paladin.Resources.Single().Current);
    }

    [Fact]
    public void ClassAbility_WithoutSupplyIsJustAnAction()
    {
        var rogue = TestCharacters.Paladin();
        rogue.Resources.Clear();

        Assert.Null(rogue.AddClassAbility("Хитрое действие", "Рывок, Отход или Засада.", ActionKind.BonusAction, 0, RechargeType.LongRest, isHealing: false));
        Assert.NotNull(rogue.AddClassAbility("", "", null, 0, RechargeType.LongRest, false));
        Assert.NotNull(rogue.AddClassAbility("Имя", "", null, -1, RechargeType.LongRest, false));

        Assert.Empty(rogue.Resources);
        Assert.Null(rogue.SpecialActions.Single().ResourceId);
        Assert.Null(rogue.UseSpecialAction(rogue.SpecialActions.Single()));
    }

    [Fact]
    public void UpdateResource_GainGoesToRemainderToo()
    {
        var aldric = DemoCharacters.Aldric();
        var pool = aldric.Resources.Single(r => r.Name == "Наложение рук");     // 30 из 30
        pool.Use(12);

        Assert.Null(aldric.UpdateResource(pool.Id, "Наложение рук", 35, RechargeType.LongRest));   // 7 уровень: 5 × 7
        Assert.Equal((23, 35), (pool.Current, pool.Max));

        Assert.Null(aldric.UpdateResource(pool.Id, "Запас", 20, RechargeType.ShortRest));
        Assert.Equal(("Запас", 20, 20, RechargeType.ShortRest), (pool.Name, pool.Current, pool.Max, pool.Recharge));

        Assert.NotNull(aldric.UpdateResource(pool.Id, "Запас", 0, RechargeType.ShortRest));
        Assert.NotNull(aldric.UpdateResource(pool.Id, " ", 5, RechargeType.ShortRest));
        Assert.NotNull(aldric.UpdateResource(Guid.NewGuid(), "Запас", 5, RechargeType.ShortRest));
        Assert.Empty(aldric.Validate());
    }

    [Fact]
    public void RemoveResource_TakesItsActionsAndEffectsAlong()
    {
        var aldric = DemoCharacters.Aldric();
        var channel = aldric.Resources.Single(r => r.Name == "Божественный канал");
        var sacredWeapon = aldric.SpecialActions.Single(a => a.Name == "Священное оружие");
        Assert.Null(aldric.UseSpecialAction(sacredWeapon));
        Assert.Contains(aldric.ActiveEffects, e => e.SourceId == sacredWeapon.Id);

        aldric.RemoveResource(channel.Id);

        Assert.DoesNotContain(aldric.Resources, r => r.Id == channel.Id);
        Assert.Equal(["Наложение рук"], aldric.SpecialActions.Select(a => a.Name));    // оба действия канала ушли
        Assert.DoesNotContain(aldric.ActiveEffects, e => e.SourceId == sacredWeapon.Id);
        Assert.Empty(aldric.Validate());
    }

    [Fact]
    public void SpecialAction_CanBeChangedAndRemoved()
    {
        var aldric = DemoCharacters.Aldric();
        var sense = aldric.SpecialActions.Single(a => a.Name == "Божественное чувство");

        Assert.Null(aldric.UpdateSpecialAction(sense.Id, "Чутьё", "Новый текст", null));
        Assert.Equal(("Чутьё", "Новый текст", (ActionKind?)null), (sense.Name, sense.Description, sense.Kind));
        Assert.NotNull(aldric.UpdateSpecialAction(sense.Id, " ", "", null));
        Assert.NotNull(aldric.UpdateSpecialAction(Guid.NewGuid(), "Имя", "", null));

        aldric.RemoveSpecialAction(sense.Id);
        Assert.Equal(2, aldric.SpecialActions.Count);
        Assert.Equal(3, aldric.Resources.Count);    // запас остаётся: им пользуется другое действие
        Assert.Empty(aldric.Validate());
    }

    [Fact]
    public void SpellSlots_CanBeAddedRaisedAndRemoved()
    {
        var paladin = TestCharacters.Paladin();     // ячейки 4 и 2
        paladin.Spellcasting!.SpendSlot(1);         // 3 из 4

        Assert.Null(paladin.SetSpellSlots(3, 2));   // новый уровень ячеек появляется полным
        Assert.Equal((2, 2), (paladin.Spellcasting.Slot(3)!.Current, paladin.Spellcasting.Slot(3)!.Max));
        Assert.Equal([1, 2, 3], paladin.Spellcasting.SlotLevels.Select(s => s.Level));

        Assert.Null(paladin.SetSpellSlots(1, 5));   // прибавка не потрачена
        Assert.Equal((4, 5), (paladin.Spellcasting.Slot(1)!.Current, paladin.Spellcasting.Slot(1)!.Max));

        Assert.Null(paladin.SetSpellSlots(1, 2));   // при уменьшении остаток только подрезается
        Assert.Equal((2, 2), (paladin.Spellcasting.Slot(1)!.Current, paladin.Spellcasting.Slot(1)!.Max));

        Assert.Null(paladin.SetSpellSlots(2, 0));   // ноль убирает уровень
        Assert.Equal([1, 3], paladin.Spellcasting.SlotLevels.Select(s => s.Level));

        Assert.NotNull(paladin.SetSpellSlots(0, 1));
        Assert.NotNull(paladin.SetSpellSlots(10, 1));
        Assert.NotNull(paladin.SetSpellSlots(1, 10));
        Assert.NotNull(paladin.SetSpellSlots(1, -1));
        Assert.Empty(paladin.Validate());
    }

    [Fact]
    public void SpellcastingSettings_NeedSpellcasting()
    {
        var fighter = TestCharacters.Paladin();
        fighter.Spellcasting = null;

        Assert.NotNull(fighter.SetSpellcastingAbility(AbilityType.Wisdom));
        Assert.NotNull(fighter.SetSpellSlots(1, 2));
        Assert.NotNull(fighter.SetSlotsOnShortRest(true));
        Assert.NotNull(fighter.SetPreparedLimit(3));
        Assert.Null(fighter.StopSpellcasting());    // убирать нечего, это не ошибка
    }

    [Fact]
    public void SpellcastingAbilityAndShortRest_AreEditable()
    {
        var paladin = TestCharacters.Paladin();

        Assert.Null(paladin.SetSpellcastingAbility(AbilityType.Wisdom));    // Мудрость 12 (+1)
        Assert.Equal(12, paladin.SpellSaveDc);

        Assert.Null(paladin.SetSlotsOnShortRest(true));
        paladin.Spellcasting!.SpendSlot(1);
        Assert.Null(paladin.ShortRest());
        Assert.Equal(4, paladin.Spellcasting.Slot(1)!.Current);
    }

    [Fact]
    public void StopSpellcasting_AsksToRemoveSpellsFirst()
    {
        var paladin = TestCharacters.Paladin();

        Assert.NotNull(paladin.StopSpellcasting());
        Assert.NotNull(paladin.Spellcasting);

        paladin.ForgetSpell(TestCharacters.Bless);
        paladin.ForgetSpell(TestCharacters.CureWounds);
        Assert.Null(paladin.StopSpellcasting());
        Assert.Null(paladin.Spellcasting);
        Assert.Empty(paladin.Validate());
    }
}
