using System.Text.Json;
using Arcanum.Domain;
using Arcanum.Domain.Creation;

namespace Arcanum.Tests.Domain;

public class CharacterDraftTests
{
    private static readonly DateTime Now = new(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>Черновик, заполненный кнопкой «Быстро»: остаётся только то, что тест хочет изменить.</summary>
    private static CharacterDraft Quick(string classId, string backgroundId, string speciesId, string name = "Тест")
    {
        var draft = new CharacterDraft();
        draft.ChooseClass(classId);
        draft.ChooseBackground(backgroundId);
        draft.ChooseSpecies(speciesId);
        Assert.Null(draft.FillQuick());
        draft.Name = name;
        return draft;
    }

    [Fact]
    public void EmptyDraft_ListsWhatIsMissing()
    {
        var draft = new CharacterDraft();

        Assert.Equal("выберите класс", draft.Missing(CreationStep.Class));
        Assert.Equal("выберите предысторию", draft.Missing(CreationStep.Background));
        Assert.Equal("выберите вид", draft.Missing(CreationStep.Species));
        Assert.Equal("распределите все шесть значений", draft.Missing(CreationStep.Abilities));
        Assert.Equal("сначала выберите класс", draft.Missing(CreationStep.ClassChoices));
        Assert.Equal("сначала выберите класс", draft.Missing(CreationStep.Equipment));
        Assert.Equal("введите имя", draft.Missing(CreationStep.Details));
        Assert.Null(draft.Missing(CreationStep.Summary));

        Assert.False(draft.IsComplete);
        Assert.Null(draft.HitPoints);
        Assert.Null(draft.ArmorClass);
        Assert.Throws<InvalidOperationException>(() => draft.Build(Now));
        Assert.NotNull(draft.FillQuick());
        Assert.NotNull(draft.Recommend());
    }

    [Fact]
    public void QuickPaladin_BuildsPlayableCharacter()
    {
        var draft = new CharacterDraft();
        draft.ChooseClass("paladin");
        draft.ChooseBackground("soldier");
        draft.ChooseSpecies("dragonborn");
        Assert.Null(draft.FillQuick());

        // Быстрое создание оставляет только имя.
        Assert.Equal("введите имя", draft.Missing(CreationStep.Details));
        Assert.All(Enum.GetValues<CreationStep>().Where(s => s != CreationStep.Details), s => Assert.Null(draft.Missing(s)));
        draft.Name = "  Сэр Тест  ";
        Assert.True(draft.IsComplete);

        var paladin = draft.Build(Now);

        Assert.Empty(paladin.Validate());
        Assert.Equal("Сэр Тест", paladin.Name);
        Assert.Equal("Паладин", paladin.CharacterClass);
        Assert.Equal("Драконорождённый", paladin.Species);
        Assert.Equal("Чёрный дракон", paladin.Lineage);
        Assert.Equal("Солдат", paladin.Background);
        Assert.Equal("Нейтральный", paladin.Alignment);
        Assert.Equal(1, paladin.Level);
        Assert.Equal(10, paladin.HitDie);
        Assert.Equal(30, paladin.Speed);
        Assert.Equal(Now, paladin.UpdatedAt);

        // Стандартный набор по таблице для паладина: Сил 15, Лов 10, Тел 13, Инт 8, Мдр 12, Хар 14.
        // Солдат повышает Силу, Ловкость или Телосложение: +2 к Силе и +1 к Телосложению.
        Assert.Equal(17, paladin.Abilities.Strength.Score);
        Assert.Equal(10, paladin.Abilities.Dexterity.Score);
        Assert.Equal(14, paladin.Abilities.Constitution.Score);
        Assert.Equal(8, paladin.Abilities.Intelligence.Score);
        Assert.Equal(12, paladin.Abilities.Wisdom.Score);
        Assert.Equal(14, paladin.Abilities.Charisma.Score);
        Assert.True(paladin.Abilities.Wisdom.IsSaveProficient);
        Assert.True(paladin.Abilities.Charisma.IsSaveProficient);
        Assert.False(paladin.Abilities.Strength.IsSaveProficient);

        Assert.Equal(12, paladin.HitPoints.Max);        // к10 + Телосложение +2
        Assert.Equal(12, paladin.HitPoints.Current);
        Assert.Equal(18, paladin.ArmorClass);           // кольчуга 16 и щит 2
        Assert.Equal(["Кольчуга", "Щит"], paladin.Armor.Select(p => p.Name));
        Assert.All(paladin.Armor, piece => Assert.True(piece.IsEquipped));

        Assert.Equal(AbilityType.Charisma, paladin.Spellcasting!.Ability);
        Assert.Equal(2, paladin.Spellcasting.Slot(1)!.Max);
        Assert.Equal(2, paladin.Spellcasting.Slot(1)!.Current);
        Assert.False(paladin.Spellcasting.RestoresSlotsOnShortRest);
        Assert.Equal(12, paladin.SpellSaveDc);          // 8 + мастерство 2 + Харизма 2

        Assert.Equal([Skill.Athletics, Skill.Intimidation, Skill.Insight, Skill.Medicine], paladin.SkillProficiencies);
        Assert.Equal(["Игровой набор на выбор"], paladin.ToolProficiencies);
        Assert.Equal(["Общий", "Общий язык жестов", "Драконий"], paladin.Languages);

        Assert.Equal(["Длинный меч", "Метательное копьё", "Копьё", "Короткий лук"], paladin.Weapons.Select(w => w.Name));
        var longsword = paladin.Weapons[0];
        Assert.Equal(AbilityType.Strength, longsword.Ability);
        Assert.Equal("1d8", longsword.DamageDice);
        Assert.True(longsword.IsMelee);
        Assert.Equal(5, paladin.AttackBonus(longsword));  // Сила +3 и мастерство +2
        Assert.Contains("Мастерство «Ослабление»", longsword.Description);
        Assert.Equal(6, paladin.Weapons[1].Quantity);
        Assert.Equal(2, paladin.Weapons[1].Weight);
        Assert.DoesNotContain("Мастерство", paladin.Weapons[2].Description);
        Assert.Equal(AbilityType.Dexterity, paladin.Weapons[3].Ability);
        Assert.Equal(["Длинный меч", "Метательное копьё"], paladin.WeaponMasteries);

        Assert.Equal(
            ["Священный символ", "Набор священника", "Стрелы", "Игровой набор", "Набор лекаря", "Колчан", "Дорожная одежда"],
            paladin.Items.Select(i => i.Name));
        var arrows = paladin.Items.Single(i => i.Name == "Стрелы");
        Assert.Equal((20, ItemCategory.Supplies), (arrows.Quantity, arrows.Category));
        Assert.True(paladin.Items[0].IsEquipped);         // символ носят на себе, остальное в рюкзаке
        Assert.False(paladin.Items[1].IsEquipped);
        Assert.Equal(23, paladin.Coins.Gold);                  // 9 из набора класса и 14 из набора предыстории

        Assert.Equal(DamageRelation.Resist, paladin.Defenses.Single(d => d.DamageType == DamageType.Acid).Relation);
        Assert.Equal(
            ["Оружие дыхания", "Тёмное зрение", "Драконий полёт", "Драконий предок: чёрный дракон", "Черта: Свирепый атакующий"],
            paladin.Features.Select(f => f.Name));
        Assert.All(paladin.Features, f => Assert.NotEqual("", f.Description));

        // Умения класса мастер не добавляет: их вносит редактор.
        Assert.Empty(paladin.Resources);
        Assert.Empty(paladin.SpecialActions);
    }

    [Fact]
    public void EveryCombination_BuildsValidCharacter()
    {
        foreach (var cls in CreationCatalog.Classes)
        foreach (var species in CreationCatalog.Species)
        foreach (var background in CreationCatalog.Backgrounds)
        {
            var draft = Quick(cls.Id, background.Id, species.Id);
            string label = $"{cls.Name}, {species.Name}, {background.Name}";

            Assert.True(draft.IsComplete, label);
            var character = draft.Build(Now);

            Assert.True(character.Validate().Count == 0, label + ": " + string.Join(" ", character.Validate()));
            Assert.Equal(draft.HitPoints, character.HitPoints.Max);
            Assert.Equal(draft.ArmorClass, character.ArmorClass);
            Assert.Equal(draft.Speed, character.Speed);
            Assert.Equal(draft.Gold, character.Coins.Gold);
            Assert.Equal(cls.SkillCount + 2 + (species.SkillChoice is null ? 0 : 1), character.SkillProficiencies.Count);
            Assert.Equal(cls.WeaponMasteryCount, character.WeaponMasteries.Count);
            Assert.Equal(3, character.Languages.Count);
            Assert.Equal(cls.SpellcastingAbility is not null, character.Spellcasting is not null);
            Assert.All(character.Weapons, w => Assert.True(w.IsProficient, label + ": " + w.Name));
            Assert.Equal(2, Enum.GetValues<AbilityType>().Count(a => character.Abilities.Get(a).IsSaveProficient));
        }
    }

    [Theory]
    [InlineData("barbarian", "soldier", "orc", 14, 13)]     // к12 + Тел 15 (+2); без доспехов 10 + Лов 13 (+1) + Тел +2
    [InlineData("barbarian", "soldier", "dwarf", 15, 13)]   // Дварфийская выносливость: ещё 1 хит
    [InlineData("monk", "criminal", "human", 10, 15)]       // к8 + Тел 14 (+2); 10 + Лов 17 (+3) + Мдр 14 (+2)
    [InlineData("wizard", "sage", "elf", 7, 11)]            // к6 + Тел 13 (+1); без доспехов 10 + Лов 12 (+1)
    [InlineData("cleric", "acolyte", "human", 9, 14)]       // к8 + Тел 13 (+1); кольчужная рубаха 13 + Лов 8 (−1) + щит 2
    [InlineData("rogue", "criminal", "halfling", 9, 14)]    // к8 + Тел 13 (+1); кожаный доспех 11 + Лов 17 (+3)
    [InlineData("druid", "sage", "gnome", 10, 14)]          // к8 + Тел 15 (+2); кожаный 11 + Лов 12 (+1) + щит 2
    public void HitPointsAndArmorClass_FollowClassAndKit(string classId, string backgroundId, string speciesId, int hitPoints, int armorClass)
    {
        var draft = Quick(classId, backgroundId, speciesId);

        Assert.Equal(hitPoints, draft.HitPoints);
        Assert.Equal(armorClass, draft.ArmorClass);

        var character = draft.Build(Now);
        Assert.Equal(hitPoints, character.HitPoints.Max);
        Assert.Equal(armorClass, character.ArmorClass);
    }

    [Fact]
    public void UnarmoredDefense_IsSpelledOutInParts()
    {
        var barbarian = Quick("barbarian", "soldier", "orc").Build(Now);
        Assert.Equal(
            [("Защита без доспехов", 10), ("Ловкость", 1), ("Телосложение", 2)],
            barbarian.ArmorClassParts().Select(p => (p.Name, p.Value)));
        Assert.Equal(AbilityType.Constitution, barbarian.UnarmoredDefenseAbility);

        var wizard = Quick("wizard", "sage", "elf").Build(Now);
        Assert.Equal([("Без доспехов", 10), ("Ловкость", 1)], wizard.ArmorClassParts().Select(p => (p.Name, p.Value)));
        Assert.Null(wizard.UnarmoredDefenseAbility);
        Assert.Empty(wizard.Armor);
    }

    [Fact]
    public void GoldInsteadOfKits_LeavesNoGear()
    {
        var draft = Quick("fighter", "soldier", "human");
        draft.ChooseKit(null);
        draft.TakesBackgroundGold = true;

        var fighter = draft.Build(Now);

        Assert.Equal(155 + 50, fighter.Coins.Gold);
        Assert.Empty(fighter.Weapons);
        Assert.Empty(fighter.Items);
        Assert.Empty(fighter.Armor);
        Assert.Equal(12, fighter.ArmorClass);   // 10 + Ловкость 15 (+2): солдат добавил +1 к 14
    }

    [Fact]
    public void FighterSecondKit_IsLightArmorAndBow()
    {
        var draft = Quick("fighter", "soldier", "human");
        draft.ChooseKit(1);
        draft.ChooseKit(7);     // такого набора нет: выбор не меняется
        Assert.Equal(1, draft.ClassKit);

        var fighter = draft.Build(Now);

        Assert.Equal(14, fighter.ArmorClass);   // проклёпанный кожаный 12 + Ловкость +2
        Assert.Equal(["Скимитар", "Короткий меч", "Длинный лук", "Копьё", "Короткий лук"], fighter.Weapons.Select(w => w.Name));
        Assert.Equal(11 + 14, fighter.Coins.Gold);
    }

    [Fact]
    public void SameWeaponFromBothKits_IsOneEntry()
    {
        var rogue = Quick("rogue", "criminal", "halfling").Build(Now);

        var dagger = rogue.Weapons.Single(w => w.Name == "Кинжал");
        Assert.Equal(4, dagger.Quantity);
        Assert.Equal(AbilityType.Dexterity, dagger.Ability);
        Assert.Equal(["Воровские инструменты"], rogue.ToolProficiencies);
    }

    [Fact]
    public void Warlock_RestoresSlotsOnShortRest()
    {
        var warlock = Quick("warlock", "sage", "tiefling").Build(Now);

        Assert.Equal(1, warlock.Spellcasting!.Slot(1)!.Max);
        Assert.True(warlock.Spellcasting.RestoresSlotsOnShortRest);
        Assert.Equal(DamageType.Poison, warlock.Defenses.Single().DamageType);
        Assert.Equal("Наследие Бездны", warlock.Lineage);
    }

    [Fact]
    public void SpeciesAndLineage_ChangeSpeedAndTraits()
    {
        var draft = Quick("ranger", "soldier", "elf");
        draft.ChooseLineage("wood-elf");
        draft.ChooseLineage("red");     // не линия эльфа: выбор не меняется
        Assert.Equal("wood-elf", draft.LineageId);
        Assert.Equal(35, draft.Speed);
        Assert.Equal(35, draft.Build(Now).Speed);

        var human = Quick("ranger", "soldier", "human").Build(Now);
        Assert.Null(human.Lineage);
        Assert.True(human.GainsInspirationOnLongRest);
        Assert.True(human.HasHeroicInspiration);
        Assert.Contains(human.Features, f => f.Name == "Находчивость");

        Assert.Equal(35, Quick("ranger", "soldier", "goliath").Build(Now).Speed);
    }

    [Fact]
    public void ChangingClass_DropsItsChoices()
    {
        var draft = Quick("fighter", "soldier", "human");
        draft.ChooseKit(1);

        Assert.False(draft.ChooseClass("fighter"));     // тот же класс: ничего не меняется
        Assert.NotEmpty(draft.ClassSkills);
        Assert.False(draft.ChooseClass("нет такого"));

        Assert.True(draft.ChooseClass("wizard"));
        Assert.Empty(draft.ClassSkills);
        Assert.Empty(draft.WeaponMasteries);
        Assert.Equal(0, draft.ClassKit);
        Assert.Equal("навыки класса: выберите ещё 2", draft.Missing(CreationStep.ClassChoices));

        // Пока выбирать было нечего, сообщать игроку не о чем.
        Assert.False(new CharacterDraft().ChooseClass("bard"));
    }

    [Fact]
    public void ChangingBackground_DropsBonusesAndOverlappingSkills()
    {
        var draft = new CharacterDraft();
        draft.ChooseClass("rogue");
        draft.ChooseSpecies("human");
        draft.ChooseBackground("soldier");
        draft.ToggleClassSkill(Skill.Stealth);
        draft.ToggleClassSkill(Skill.Acrobatics);
        draft.ChooseSpeciesSkill(Skill.SleightOfHand);
        draft.SetPlusTwo(AbilityType.Strength);
        draft.SetPlusOne(AbilityType.Dexterity);

        draft.ChooseBackground("criminal");     // даёт Ловкость рук и Скрытность

        Assert.Equal([Skill.Acrobatics], draft.ClassSkills);
        Assert.Null(draft.SpeciesSkill);
        Assert.Null(draft.PlusTwo);
        Assert.Null(draft.PlusOne);
    }

    [Fact]
    public void Skills_CannotBeTakenTwice()
    {
        var draft = new CharacterDraft();
        draft.ChooseClass("fighter");
        draft.ChooseBackground("soldier");      // Атлетика и Запугивание
        draft.ChooseSpecies("human");

        draft.ToggleClassSkill(Skill.Athletics);        // уже дала предыстория
        draft.ToggleClassSkill(Skill.Arcana);           // воину не предлагается
        Assert.Empty(draft.ClassSkills);

        draft.ChooseSpeciesSkill(Skill.Perception);
        draft.ToggleClassSkill(Skill.Perception);       // уже дал вид
        Assert.Empty(draft.ClassSkills);

        draft.ToggleClassSkill(Skill.History);
        draft.ToggleClassSkill(Skill.Insight);
        draft.ToggleClassSkill(Skill.Survival);         // третий сверх двух
        Assert.Equal([Skill.History, Skill.Insight], draft.ClassSkills);

        draft.ChooseSpeciesSkill(Skill.History);        // уже взят у класса
        Assert.Equal(Skill.Perception, draft.SpeciesSkill);
        draft.ChooseSpeciesSkill(Skill.Arcana);         // человеку доступен любой навык
        Assert.Equal(Skill.Arcana, draft.SpeciesSkill);

        draft.ToggleClassSkill(Skill.History);          // повторное нажатие снимает
        Assert.Equal([Skill.Insight], draft.ClassSkills);
        Assert.Equal([Skill.Athletics, Skill.Intimidation, Skill.Arcana, Skill.Insight], draft.Skills);
    }

    [Fact]
    public void Elf_ChoosesKeenSensesSkill()
    {
        var draft = new CharacterDraft();
        draft.ChooseSpecies("elf");

        draft.ChooseSpeciesSkill(Skill.Arcana);     // не из списка Обострённых чувств
        Assert.Null(draft.SpeciesSkill);
        draft.ChooseSpeciesSkill(Skill.Survival);
        Assert.Equal(Skill.Survival, draft.SpeciesSkill);

        draft.ChooseSpecies("dwarf");               // смена вида сбрасывает его навык и линию
        Assert.Null(draft.SpeciesSkill);
        Assert.Null(draft.LineageId);
    }

    [Fact]
    public void Species_NeedsLineageAndTwoLanguages()
    {
        var draft = new CharacterDraft();
        draft.ChooseSpecies("tiefling");
        Assert.Equal("выберите: дьявольское наследие", draft.Missing(CreationStep.Species));

        draft.ChooseLineage("infernal");
        Assert.Equal("языки: выберите ещё 2", draft.Missing(CreationStep.Species));

        draft.ToggleLanguage("Эльфийский");
        draft.ToggleLanguage("Клингонский");    // нет в списке стандартных
        Assert.Equal("языки: выберите ещё 1", draft.Missing(CreationStep.Species));

        draft.ToggleLanguage("Орочий");
        draft.ToggleLanguage("Гномий");         // третий сверх двух
        Assert.Equal(["Эльфийский", "Орочий"], draft.Languages);
        Assert.Null(draft.Missing(CreationStep.Species));

        draft.ToggleLanguage("Эльфийский");     // повторное нажатие снимает
        Assert.Equal(["Орочий"], draft.Languages);
    }

    [Fact]
    public void Masteries_FollowClassLimitAndRules()
    {
        var draft = new CharacterDraft();
        draft.ChooseClass("barbarian");

        draft.ToggleMastery("longbow");     // у варвара только рукопашное
        draft.ToggleMastery("нет такого");
        Assert.Empty(draft.WeaponMasteries);

        draft.ToggleMastery("greataxe");
        draft.ToggleMastery("handaxe");
        draft.ToggleMastery("maul");        // третье сверх двух
        Assert.Equal(["greataxe", "handaxe"], draft.WeaponMasteries);
        Assert.DoesNotContain(draft.MasteryOptions, w => w.IsRanged);

        draft.ChooseClass("wizard");
        Assert.Empty(draft.MasteryOptions);
        draft.ToggleMastery("dagger");
        Assert.Empty(draft.WeaponMasteries);
    }

    [Fact]
    public void StandardArray_AssignSwapsAndClears()
    {
        var draft = new CharacterDraft();

        draft.Assign(AbilityType.Strength, 0);      // 15
        draft.Assign(AbilityType.Dexterity, 1);     // 14
        Assert.Equal(15, draft.BaseScore(AbilityType.Strength));
        Assert.Equal(14, draft.BaseScore(AbilityType.Dexterity));
        Assert.Null(draft.BaseScore(AbilityType.Charisma));

        draft.Assign(AbilityType.Dexterity, 0);     // занятое значение меняется местами
        Assert.Equal(14, draft.BaseScore(AbilityType.Strength));
        Assert.Equal(15, draft.BaseScore(AbilityType.Dexterity));

        draft.Assign(AbilityType.Charisma, 1);      // у Харизмы значения не было: Сила остаётся без него
        Assert.Null(draft.BaseScore(AbilityType.Strength));
        Assert.Equal(14, draft.BaseScore(AbilityType.Charisma));

        draft.Assign(AbilityType.Charisma, 1);      // повторное нажатие снимает
        Assert.Null(draft.BaseScore(AbilityType.Charisma));

        draft.Assign(AbilityType.Wisdom, 9);        // такого значения нет
        Assert.Null(draft.BaseScore(AbilityType.Wisdom));

        draft.SetMethod(AbilityMethod.Rolled);      // номера относились к прежнему набору
        Assert.All(draft.Assigned, slot => Assert.Null(slot));
    }

    [Fact]
    public void Rolled_NeedsSixRollsInRange()
    {
        var draft = new CharacterDraft();
        draft.ChooseClass("wizard");
        draft.ChooseBackground("sage");
        draft.SetMethod(AbilityMethod.Rolled);

        draft.SetRoll(0, 19);
        draft.SetRoll(1, 2);
        Assert.Null(draft.Rolls[0]);
        Assert.Null(draft.Rolls[1]);
        Assert.Equal("введите шесть бросков от 3 до 18", draft.Missing(CreationStep.Abilities));
        Assert.NotNull(draft.Recommend());

        int[] rolls = [9, 18, 12, 3, 15, 11];
        for (int i = 0; i < rolls.Length; i++) draft.SetRoll(i, rolls[i]);
        Assert.Equal("распределите все шесть значений", draft.Missing(CreationStep.Abilities));

        Assert.Null(draft.Recommend());

        // У волшебника по таблице порядок важности: Инт, Мдр, Тел, Лов, Хар, Сил. Лучший бросок идёт в Интеллект.
        Assert.Equal(18, draft.BaseScore(AbilityType.Intelligence));
        Assert.Equal(15, draft.BaseScore(AbilityType.Wisdom));
        Assert.Equal(12, draft.BaseScore(AbilityType.Constitution));
        Assert.Equal(11, draft.BaseScore(AbilityType.Dexterity));
        Assert.Equal(9, draft.BaseScore(AbilityType.Charisma));
        Assert.Equal(3, draft.BaseScore(AbilityType.Strength));

        // Мудрец: +2 к Интеллекту, но выше 20 прибавка не поднимает.
        Assert.Equal(AbilityType.Intelligence, draft.PlusTwo);
        Assert.Equal(AbilityType.Wisdom, draft.PlusOne);
        Assert.Equal(20, draft.Score(AbilityType.Intelligence));
        Assert.Equal(16, draft.Score(AbilityType.Wisdom));
        Assert.Equal(-4, draft.Modifier(AbilityType.Strength));
        Assert.Null(draft.Missing(CreationStep.Abilities));

        draft.SetRoll(3, null);     // стёртый бросок снова делает шаг незаполненным
        Assert.NotNull(draft.Missing(CreationStep.Abilities));
    }

    [Fact]
    public void PointBuy_StaysWithinBudget()
    {
        var draft = new CharacterDraft();
        draft.ChooseClass("fighter");
        draft.ChooseBackground("soldier");
        draft.SetMethod(AbilityMethod.PointBuy);

        Assert.Equal(27, draft.PointsLeft);
        Assert.Equal(8, draft.BaseScore(AbilityType.Strength));

        draft.Buy(AbilityType.Strength, -1);        // ниже 8 не опускается
        Assert.Equal(8, draft.BaseScore(AbilityType.Strength));

        for (int i = 0; i < 10; i++) draft.Buy(AbilityType.Strength, 1);
        Assert.Equal(15, draft.BaseScore(AbilityType.Strength));   // выше 15 не поднимается
        Assert.Equal(18, draft.PointsLeft);

        for (int i = 0; i < 10; i++) draft.Buy(AbilityType.Dexterity, 1);
        for (int i = 0; i < 10; i++) draft.Buy(AbilityType.Constitution, 1);
        Assert.Equal(0, draft.PointsLeft);          // три значения по 15 стоят ровно 27
        draft.Buy(AbilityType.Wisdom, 1);           // очков больше нет
        Assert.Equal(8, draft.BaseScore(AbilityType.Wisdom));

        draft.Buy(AbilityType.Constitution, -1);    // 15 → 14 возвращает два очка
        Assert.Equal(2, draft.PointsLeft);
        draft.Buy(AbilityType.Wisdom, 1);
        draft.Buy(AbilityType.Wisdom, 1);
        Assert.Equal(10, draft.BaseScore(AbilityType.Wisdom));

        Assert.Null(draft.Recommend());             // рекомендация для покупки — строка таблицы класса
        Assert.Equal([15, 14, 13, 8, 10, 12], draft.Bought);
        Assert.Equal(0, draft.PointsLeft);
        Assert.Null(draft.Missing(CreationStep.Abilities));
    }

    [Fact]
    public void BackgroundBonus_IsTwoAndOneOrSpread()
    {
        var draft = Quick("fighter", "soldier", "human");   // Сил 15, Лов 14, Тел 13
        Assert.Equal(AbilityType.Strength, draft.PlusTwo);
        Assert.Equal(AbilityType.Dexterity, draft.PlusOne);

        draft.SetPlusTwo(AbilityType.Charisma);     // солдат Харизму не повышает
        draft.SetPlusOne(AbilityType.Strength);     // +2 и +1 идут в разные характеристики
        Assert.Equal(AbilityType.Strength, draft.PlusTwo);
        Assert.Equal(AbilityType.Dexterity, draft.PlusOne);

        draft.SetPlusTwo(AbilityType.Dexterity);    // +2 забирает характеристику у +1
        Assert.Null(draft.PlusOne);
        Assert.Equal("распределите прибавки предыстории", draft.Missing(CreationStep.Abilities));
        draft.SetPlusOne(AbilityType.Constitution);
        Assert.Equal(15, draft.Score(AbilityType.Strength));
        Assert.Equal(16, draft.Score(AbilityType.Dexterity));
        Assert.Equal(14, draft.Score(AbilityType.Constitution));

        draft.SpreadsBonus = true;
        Assert.Equal(16, draft.Score(AbilityType.Strength));
        Assert.Equal(15, draft.Score(AbilityType.Dexterity));
        Assert.Equal(14, draft.Score(AbilityType.Constitution));
        Assert.Equal(12, draft.Score(AbilityType.Charisma));
        Assert.Null(draft.Missing(CreationStep.Abilities));
    }

    [Fact]
    public void AbilitiesStep_WaitsForBackground()
    {
        var draft = new CharacterDraft();
        draft.ChooseClass("bard");
        Assert.Null(draft.Recommend());

        Assert.Equal("сначала выберите предысторию: она даёт прибавки", draft.Missing(CreationStep.Abilities));
    }

    [Fact]
    public void CustomBackground_WorksLikeOneFromTheBook()
    {
        var draft = new CharacterDraft();
        draft.ChooseClass("rogue");
        draft.ChooseSpecies("halfling");
        draft.ChooseBackground(CharacterDraft.CustomBackgroundId);

        Assert.Equal("назовите предысторию", draft.Missing(CreationStep.Background));
        Assert.Null(draft.Background);

        draft.Custom.Name = "Моряк";
        Assert.Equal("характеристики предыстории: выберите ещё 3", draft.Missing(CreationStep.Background));
        draft.ToggleCustomAbility(AbilityType.Strength);
        draft.ToggleCustomAbility(AbilityType.Dexterity);
        draft.ToggleCustomAbility(AbilityType.Wisdom);
        draft.ToggleCustomAbility(AbilityType.Charisma);    // четвёртая сверх трёх
        Assert.Equal(3, draft.Custom.Abilities.Count);

        Assert.Equal("навыки предыстории: выберите ещё 2", draft.Missing(CreationStep.Background));
        draft.ToggleClassSkill(Skill.Acrobatics);
        draft.ToggleCustomSkill(Skill.Acrobatics);
        draft.ToggleCustomSkill(Skill.Perception);
        Assert.Equal("выберите черту происхождения", draft.Missing(CreationStep.Background));
        Assert.Empty(draft.ClassSkills);    // навык занят предысторией, даже пока она заполнена не до конца

        draft.Custom.Feat = "Драчун";
        draft.Custom.Tool = "Инструменты навигатора";
        Assert.Null(draft.Missing(CreationStep.Background));
        Assert.NotNull(draft.Background);

        Assert.Null(draft.FillQuick());
        draft.Name = "Тест";
        Assert.DoesNotContain(Skill.Acrobatics, draft.ClassSkills);

        var rogue = draft.Build(Now);

        Assert.Empty(rogue.Validate());
        Assert.Equal("Моряк", rogue.Background);
        Assert.Equal(4, rogue.SkillProficiencies.Count(s => s is not (Skill.Acrobatics or Skill.Perception)));
        Assert.Contains("Инструменты навигатора", rogue.ToolProficiencies);
        Assert.Equal(8 + 50, rogue.Coins.Gold);                   // своя предыстория даёт только 50 зм
        Assert.Equal("", rogue.Features.Single(f => f.Name == "Черта: Драчун").Description);
        Assert.Equal(17, rogue.Abilities.Dexterity.Score);  // +2 к Ловкости из трёх выбранных

        // Убранная характеристика перестаёт получать прибавку.
        draft.ToggleCustomAbility(AbilityType.Dexterity);
        Assert.Null(draft.PlusTwo);
        Assert.Null(draft.Background);
    }

    [Fact]
    public void CustomBackgroundSkill_DisplacesSameClassSkill()
    {
        var draft = new CharacterDraft();
        draft.ChooseClass("rogue");
        draft.ChooseBackground(CharacterDraft.CustomBackgroundId);
        draft.Custom.Name = "Моряк";
        draft.Custom.Feat = "Умелый";
        foreach (var ability in new[] { AbilityType.Strength, AbilityType.Dexterity, AbilityType.Wisdom }) draft.ToggleCustomAbility(ability);
        draft.ToggleCustomSkill(Skill.Perception);
        draft.ToggleClassSkill(Skill.Acrobatics);

        draft.ToggleCustomSkill(Skill.Acrobatics);      // предыстория забрала навык себе

        Assert.Empty(draft.ClassSkills);
        Assert.NotEqual("", CreationCatalog.FeatDescription(draft.Background!.Feat));
    }

    [Fact]
    public void Details_NeedNameAndAlignment()
    {
        var draft = Quick("bard", "acolyte", "human", name: " ");
        Assert.Equal("введите имя", draft.Missing(CreationStep.Details));

        draft.Name = "Лира";
        draft.Alignment = null;
        Assert.Equal("выберите мировоззрение", draft.Missing(CreationStep.Details));

        draft.Alignment = "Хаотично-добрый";
        draft.Appearance = "  Рыжая коса  ";
        var bard = draft.Build(Now);

        Assert.Equal("Хаотично-добрый", bard.Alignment);
        Assert.Equal("Рыжая коса", bard.Appearance);
        Assert.Null(bard.Biography);
    }

    [Fact]
    public void Draft_SurvivesSavingAsJson()
    {
        var draft = Quick("ranger", "criminal", "elf", name: "Сильван");
        draft.ChooseLineage("drow");
        draft.Appearance = "Седые волосы";

        var restored = JsonSerializer.Deserialize<CharacterDraft>(JsonSerializer.Serialize(draft))!;

        Assert.True(restored.IsComplete);
        var expected = draft.Build(Now);
        var actual = restored.Build(Now);
        actual.Id = expected.Id;
        // Идентификаторы частей у каждой сборки свои, поэтому сравниваются значения, а не объекты целиком.
        Assert.Equal(expected.Abilities.Dexterity.Score, actual.Abilities.Dexterity.Score);
        Assert.Equal(expected.SkillProficiencies, actual.SkillProficiencies);
        Assert.Equal(expected.Weapons.Select(w => (w.Name, w.Description)), actual.Weapons.Select(w => (w.Name, w.Description)));
        Assert.Equal(expected.Features.Select(f => f.Name), actual.Features.Select(f => f.Name));
        Assert.Equal(expected.Lineage, actual.Lineage);
        Assert.Equal(expected.Coins.Gold, actual.Coins.Gold);
        Assert.Equal("Седые волосы", actual.Appearance);

        // Сохраняются только выборы: справочник в черновик не попадает.
        Assert.DoesNotContain("Следопыт", JsonSerializer.Serialize(draft));
    }
}
