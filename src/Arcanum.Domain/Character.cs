using System.Text.Json;

namespace Arcanum.Domain;

/// <summary>
/// Персонаж — корень агрегата: все его части (хиты, характеристики, ресурсы, защиты, колдовство)
/// меняются только через его методы и сохраняются вместе с ним.
/// </summary>
public partial class Character
{
    public const int MinLevel = 1;
    public const int MaxLevel = 20;
    public const int ShortRestMinutes = 60;

    private const string NeedsHitPointToRest = "Чтобы начать отдых, нужен хотя бы 1 хит.";

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Species { get; set; } = "";

    /// <summary>Выбор внутри вида: линия эльфа, драконий предок, наследие тифлинга.</summary>
    public string? Lineage { get; set; }

    public string? Background { get; set; }
    public string CharacterClass { get; set; } = "";
    public string? Subclass { get; set; }
    public int Level { get; set; } = MinLevel;
    public int HitDie { get; set; } = 8;
    public int Speed { get; set; } = 30;

    /// <summary>Кампания, в которой играет персонаж: подпись на экране выбора.</summary>
    public string? Campaign { get; set; }

    public string? Alignment { get; set; }
    public string? Appearance { get; set; }
    public string? Biography { get; set; }

    public int AttacksPerAction { get; set; } = 1;

    /// <summary>Характеристика, модификатор которой прибавляется ко всем спасброскам, как у Ауры защиты.</summary>
    public AbilityType? SaveBonusAbility { get; set; }

    public bool HasHeroicInspiration { get; set; }

    /// <summary>Получает вдохновение после каждого долгого отдыха, как человек.</summary>
    public bool GainsInspirationOnLongRest { get; set; }

    // Время последней правки в UTC: при синхронизации побеждает более поздняя копия.
    public DateTime UpdatedAt { get; set; }

    public Abilities Abilities { get; set; } = new();
    public HitPoints HitPoints { get; set; } = new();
    public DeathSaves DeathSaves { get; set; } = new();
    public Concentration Concentration { get; set; } = new();
    public TurnState Turn { get; set; } = new();
    public Spellcasting? Spellcasting { get; set; }
    public List<Resource> Resources { get; set; } = [];
    public List<Feature> Features { get; set; } = [];
    public List<Defense> Defenses { get; set; } = [];
    public List<Weapon> Weapons { get; set; } = [];

    /// <summary>Доспехи, щиты и предметы с прибавкой к классу брони. В расчёт идут только надетые.</summary>
    public List<ArmorPiece> Armor { get; set; } = [];

    /// <summary>Вещи, которые в расчётах не участвуют: зелья, припасы, книги.</summary>
    public List<Item> Items { get; set; } = [];

    public Coins Coins { get; set; } = new();

    /// <summary>
    /// Вторая характеристика защиты без доспехов: Телосложение у варвара, Мудрость у монаха.
    /// null — без доспеха действует обычное правило 10 + Ловкость.
    /// </summary>
    public AbilityType? UnarmoredDefenseAbility { get; set; }
    public List<SpecialAction> SpecialActions { get; set; } = [];
    public List<ActiveEffect> ActiveEffects { get; set; } = [];

    /// <summary>Навыки, которыми персонаж владеет. Бонус навыка считает SkillBonus.</summary>
    public List<Skill> SkillProficiencies { get; set; } = [];

    /// <summary>Навыки с компетентностью: бонус мастерства к ним удваивается. Только из числа тех, которыми персонаж владеет.</summary>
    public List<Skill> SkillExpertise { get; set; } = [];

    public List<string> ToolProficiencies { get; set; } = [];
    public List<string> Languages { get; set; } = [];

    /// <summary>Виды оружия, с которыми персонаж применяет свойство мастерства.</summary>
    public List<string> WeaponMasteries { get; set; } = [];

    // --- Производные значения: не хранятся, считаются из базы ---

    /// <summary>Бонус мастерства по уровню: 1–4 → +2, 5–8 → +3, 9–12 → +4, 13–16 → +5, 17–20 → +6.</summary>
    public int ProficiencyBonus => 2 + (Level - 1) / 4;

    public int Initiative => Abilities.Dexterity.Modifier;

    public bool IsProficient(Skill skill) => SkillProficiencies.Contains(skill);

    public bool HasExpertise(Skill skill) => IsProficient(skill) && SkillExpertise.Contains(skill);

    public int SkillBonus(Skill skill) =>
        Abilities.Get(skill.Ability()).Modifier
        + (IsProficient(skill) ? ProficiencyBonus : 0)
        + (HasExpertise(skill) ? ProficiencyBonus : 0);

    public int PassivePerception => 10 + SkillBonus(Skill.Perception);

    /// <summary>Класс брони без эффектов: сумма слагаемых из ArmorClassParts.</summary>
    public int BaseArmorClass => ArmorClassParts().Sum(part => part.Value);

    public int ArmorClass => BaseArmorClass + ActiveEffects.Sum(e => e.ArmorClassBonus);

    public int SavingThrow(AbilityType ability)
    {
        var score = Abilities.Get(ability);
        return score.Modifier + (score.IsSaveProficient ? ProficiencyBonus : 0) + SaveBonus;
    }

    /// <summary>Прибавка ко всем спасброскам, минимум +1, если она вообще есть.</summary>
    public int SaveBonus => SaveBonusAbility is AbilityType source ? Math.Max(1, Abilities.Get(source).Modifier) : 0;

    /// <summary>Кость, которую эффекты добавляют к спасброскам, например d4 от Благословения.</summary>
    public string? SaveDie => ActiveEffects.Select(e => e.SaveDie).FirstOrDefault(die => die is not null);

    /// <summary>Кость, которую эффекты добавляют к броскам атаки.</summary>
    public string? AttackDie => ActiveEffects.Select(e => e.AttackDie).FirstOrDefault(die => die is not null);

    public int AttackBonus(Weapon weapon) =>
        Abilities.Get(weapon.Ability).Modifier
        + (weapon.IsProficient ? ProficiencyBonus : 0)
        + (weapon.IsMelee ? ActiveEffects.Sum(e => e.MeleeAttackBonus) : 0);

    public int DamageBonus(Weapon weapon) => Abilities.Get(weapon.Ability).Modifier;

    public bool IsDead => HitPoints.Current == 0 && DeathSaves.Failures >= DeathSaves.Limit;

    /// <summary>Сложность спасброска от заклинаний: 8 + мастерство + модификатор заклинательной характеристики.</summary>
    public int? SpellSaveDc => Spellcasting is null ? null : 8 + SpellAttackBonus;

    public int? SpellAttackBonus =>
        Spellcasting is null ? null : ProficiencyBonus + Abilities.Get(Spellcasting.Ability).Modifier;

    // --- Хиты ---

    /// <summary>Что сделает удар, без изменения персонажа. Этот же расчёт применяет TakeDamage.</summary>
    public DamageOutcome PreviewDamage(int amount, DamageType? type = null, bool isCritical = false)
    {
        var defense = type is null ? null : Defenses.FirstOrDefault(d => d.DamageType == type);
        int taken = Math.Max(0, amount);
        if (defense is not null)
        {
            taken = defense.Apply(taken);
        }

        var after = new HitPoints { Current = HitPoints.Current, Max = HitPoints.Max, Temp = HitPoints.Temp };
        after.TakeDamage(taken);

        int absorbed = HitPoints.Temp - after.Temp;
        int leftover = taken - absorbed;
        bool wasDown = HitPoints.Current == 0;

        // Смерть считается по урону, дошедшему до хитов. Провал при нуле хитов — по любому урону:
        // поглощённый временными хитами всё равно получен, как и для проверки концентрации.
        bool isFatal = wasDown
            ? leftover >= HitPoints.Max
            : after.Current == 0 && leftover - HitPoints.Current >= HitPoints.Max;
        int failures = wasDown && taken > 0 && !isFatal ? (isCritical ? 2 : 1) : 0;

        bool concentrating = Concentration.IsActive;
        bool endsConcentration = concentrating && after.Current == 0;
        int? concentrationDc = concentrating && taken > 0 && !endsConcentration ? Concentration.SaveDc(taken) : null;

        return new DamageOutcome(taken, defense?.Relation, absorbed, after.Current, after.Temp,
            failures, isFatal, concentrationDc, endsConcentration);
    }

    /// <summary>Нанести урон с учётом защит, временных хитов, спасбросков от смерти и концентрации.</summary>
    public DamageOutcome TakeDamage(int amount, DamageType? type = null, bool isCritical = false)
    {
        var outcome = PreviewDamage(amount, type, isCritical);

        HitPoints.Current = outcome.HitPointsAfter;
        HitPoints.Temp = outcome.TempAfter;
        if (outcome.DeathFailures > 0)
        {
            DeathSaves.AddDamageFailures(outcome.DeathFailures);
        }
        if (outcome.IsFatal)
        {
            DeathSaves.MarkDead();
        }
        if (outcome.EndsConcentration)
        {
            DropConcentration();
        }
        return outcome;
    }

    /// <summary>Сколько хитов вернёт лечение. Мёртвого обычное лечение не поднимает.</summary>
    public int PreviewHeal(int amount) =>
        IsDead ? 0 : Math.Min(HitPoints.Max - HitPoints.Current, Math.Max(0, amount));

    /// <summary>Лечение. Подъём с нуля возвращает сознание, поэтому спасброски от смерти сбрасываются.</summary>
    public int Heal(int amount)
    {
        int gained = PreviewHeal(amount);
        if (gained == 0) return 0;

        bool wasDown = HitPoints.Current == 0;
        HitPoints.Heal(gained);
        if (wasDown)
        {
            DeathSaves.Reset();
        }
        return gained;
    }

    /// <summary>Вернуть мёртвого к жизни с 1 хитом: так работают заклинания воскрешения из SRD.</summary>
    public void Revive()
    {
        if (!IsDead) return;
        HitPoints.Current = 1;
        DeathSaves.Reset();
    }

    /// <summary>Почему сейчас нельзя отметить спасбросок от смерти; null — можно.</summary>
    public string? DeathSaveError() =>
        HitPoints.Current > 0 ? "Спасброски от смерти нужны только при 0 хитов."
        : IsDead ? "Персонаж мёртв."
        : DeathSaves.IsStable ? "Состояние стабильно: спасброски больше не нужны."
        : Turn.DeathSaveRolled ? "Спасбросок от смерти делается один раз за ход. Следующий — после «Новый ход»."
        : null;

    /// <summary>
    /// Отметить бросок этого хода. Ограничен именно бросок, а не число провалов: при выпавшей единице
    /// их два, а урон при нуле хитов добавляет провалы отдельно. Возвращает текст ошибки или null.
    /// </summary>
    public string? RollDeathSave(DeathSaveResult result)
    {
        var error = DeathSaveError();
        if (error is not null) return error;

        Turn.DeathSaveRolled = true;
        switch (result)
        {
            case DeathSaveResult.Success:
                DeathSaves.AddSuccess();
                break;
            case DeathSaveResult.Failure:
                DeathSaves.AddFailure();
                break;
            case DeathSaveResult.RolledOne:
                DeathSaves.AddFailure();
                DeathSaves.AddFailure();
                break;
            case DeathSaveResult.RolledTwenty:
                Heal(1);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(result), result, null);
        }
        return null;
    }

    /// <summary>Снять ошибочно отмеченный кружок. Бросок этого хода снова доступен.</summary>
    public void UndoDeathSave(bool isSuccess)
    {
        if (isSuccess) DeathSaves.Set(DeathSaves.Successes - 1, DeathSaves.Failures);
        else DeathSaves.Set(DeathSaves.Successes, DeathSaves.Failures - 1);
        Turn.DeathSaveRolled = false;
    }

    // --- Ход и действия ---

    public void NewTurn() => Turn.Reset();

    /// <summary>Почему сейчас нельзя атаковать; null — можно.</summary>
    public string? AttackError(ActionKind kind = ActionKind.Action) =>
        HitPoints.Current == 0 ? "Без сознания нельзя действовать."
        : Turn.IsUsed(kind) ? "Это действие в этот ход уже потрачено."
        : null;

    /// <summary>Атака тратит действие или реакцию. Возвращает текст ошибки или null.</summary>
    public string? Attack(ActionKind kind = ActionKind.Action)
    {
        var error = AttackError(kind);
        if (error is not null) return error;

        Turn.Use(kind);
        return null;
    }

    /// <summary>Почему сейчас нельзя применить особое действие; null — можно.</summary>
    public string? SpecialActionError(SpecialAction action, int? amount = null)
    {
        if (HitPoints.Current == 0) return "Без сознания нельзя действовать.";
        if (action.Kind is ActionKind kind && Turn.IsUsed(kind)) return "Это действие в этот ход уже потрачено.";

        var resource = action.ResourceId is Guid id ? Resource(id) : null;
        if (action.ResourceId is not null && resource is null) return "Ресурс этого действия не найден.";

        if (action.IsHealing)
        {
            if (resource is null) return "Лечению нужен запас.";
            if (HealingFromResource(resource, amount) <= 0) return "Лечить нечем: запас пуст или хиты полные.";
        }
        else if (resource is not null && resource.Current < action.Cost)
        {
            return $"Не хватает: {resource.Name}.";
        }

        if (action.EffectMinutes is not null && ActiveEffects.Any(e => e.SourceId == action.Id))
            return "Этот эффект уже действует.";
        return null;
    }

    /// <summary>Применить особое действие. Возвращает текст ошибки или null.</summary>
    public string? UseSpecialAction(SpecialAction action, int? amount = null)
    {
        var error = SpecialActionError(action, amount);
        if (error is not null) return error;

        var resource = action.ResourceId is Guid id ? Resource(id) : null;
        if (action.IsHealing)
        {
            int healed = HealingFromResource(resource!, amount);
            resource!.Use(healed);
            Heal(healed);
        }
        else
        {
            resource?.Use(action.Cost);
        }

        if (action.Kind is ActionKind kind) Turn.Use(kind);

        if (action.EffectMinutes is int minutes)
        {
            ActiveEffects.Add(new ActiveEffect
            {
                Name = action.Name,
                Description = action.Description,
                SourceId = action.Id,
                DurationMinutes = minutes,
                MeleeAttackBonus = action.MeleeBonusAbility is AbilityType ability
                    ? Math.Max(1, Abilities.Get(ability).Modifier)
                    : 0,
            });
        }
        return null;
    }

    private int HealingFromResource(Resource resource, int? amount) =>
        Math.Min(amount ?? 1, Math.Min(resource.Current, HitPoints.Max - HitPoints.Current));

    /// <summary>Снять эффект. Эффект концентрации снимается вместе с самой концентрацией.</summary>
    public void EndEffect(Guid effectId)
    {
        var effect = ActiveEffects.FirstOrDefault(e => e.Id == effectId);
        if (effect is null) return;

        if (effect.IsConcentration)
        {
            DropConcentration();
        }
        else
        {
            ActiveEffects.Remove(effect);
        }
    }

    // --- Ресурсы и отдых ---

    public Resource? Resource(Guid id) => Resources.FirstOrDefault(r => r.Id == id);

    /// <summary>Отдых длится час. Возвращает текст ошибки или null.</summary>
    public string? ShortRest()
    {
        if (HitPoints.Current == 0) return NeedsHitPointToRest;

        if (Spellcasting is { RestoresSlotsOnShortRest: true })
        {
            Spellcasting.RestoreAllSlots();
        }
        foreach (var resource in Resources)
        {
            if (resource.Recharge == RechargeType.ShortRest) resource.RestoreAll();
            else if (resource.Recharge == RechargeType.OneOnShortRest) resource.Restore();
        }

        if (ActiveEffects.Any(e => e.IsConcentration && e.EndsOnShortRest))
        {
            DropConcentration();
        }
        ActiveEffects.RemoveAll(e => e.EndsOnShortRest);
        Turn.Reset();
        return null;
    }

    /// <summary>
    /// Долгий отдых включает короткий: восстанавливается всё, эффекты и концентрация заканчиваются,
    /// спасброски сбрасываются. Возвращает текст ошибки или null.
    /// </summary>
    public string? LongRest()
    {
        if (HitPoints.Current == 0) return NeedsHitPointToRest;

        HitPoints.Current = HitPoints.Max;
        HitPoints.Temp = 0;
        Spellcasting?.RestoreAllSlots();
        foreach (var resource in Resources)
        {
            resource.RestoreAll();
        }
        DropConcentration();
        ActiveEffects.Clear();
        DeathSaves.Reset();
        Turn.Reset();
        if (GainsInspirationOnLongRest)
        {
            HasHeroicInspiration = true;
        }
        return null;
    }

    // --- Заклинания ---

    /// <summary>
    /// Дать персонажу колдовство без ячеек: так появляются заговоры от вида или черты у того,
    /// чей класс заклинаний не даёт. Возвращает текст ошибки или null.
    /// </summary>
    public string? StartSpellcasting(AbilityType ability)
    {
        if (Spellcasting is not null) return "Персонаж уже владеет колдовством.";

        Spellcasting = new Spellcasting { Ability = ability };
        return null;
    }

    /// <summary>Добавить заклинание в список известных. Возвращает текст ошибки или null.</summary>
    public string? LearnSpell(Spell spell)
    {
        if (Spellcasting is null) return NoSpellcasting;
        if (Spellcasting.KnownSpellIds.Contains(spell.Id)) return "Персонаж уже знает это заклинание.";

        Spellcasting.KnownSpellIds.Add(spell.Id);
        return null;
    }

    /// <summary>
    /// Убрать заклинание из известных. Концентрация на нём прерывается. Заклинание, которое накладывает
    /// умение без ячейки, убрать нельзя: умение осталось бы без него. Возвращает текст ошибки или null.
    /// </summary>
    public string? ForgetSpell(Guid spellId)
    {
        if (Spellcasting is null || !Spellcasting.KnownSpellIds.Contains(spellId)) return "Персонаж не знает этого заклинания.";

        var dependent = Resources.FirstOrDefault(r => r.FreeSpellId == spellId);
        if (dependent is not null) return $"Это заклинание накладывает умение «{dependent.Name}»: убрать его нельзя.";

        if (Concentration.SpellId == spellId) DropConcentration();
        Spellcasting.KnownSpellIds.Remove(spellId);
        Spellcasting.PreparedSpellIds.Remove(spellId);
        return null;
    }

    /// <summary>Заряд, который наложит заклинание без ячейки; null — такого заряда сейчас нет.</summary>
    public Resource? FreeCastFor(Spell spell) =>
        Resources.FirstOrDefault(r => r.FreeSpellId == spell.Id && r.Current > 0);

    /// <summary>Уровни ячеек, которыми сейчас можно наложить заклинание.</summary>
    public List<int> AvailableSlotLevels(Spell spell) =>
        Spellcasting?.SlotLevels
            .Where(s => s.Level >= spell.Level && s.Current > 0)
            .Select(s => s.Level)
            .Order()
            .ToList() ?? [];

    /// <summary>Почему сейчас нельзя наложить заклинание; null — можно.</summary>
    public string? CastError(Spell spell, int? slotLevel = null, bool useFreeCast = false)
    {
        if (Spellcasting is null) return "Персонаж не владеет колдовством.";
        if (!Spellcasting.KnownSpellIds.Contains(spell.Id)) return "Персонаж не знает этого заклинания.";
        if (!IsPrepared(spell)) return "Заклинание не подготовлено.";
        if (HitPoints.Current == 0) return "Без сознания нельзя действовать.";

        var action = spell.CastingAction;
        if (action is ActionKind kind && Turn.IsUsed(kind)) return "Это действие в этот ход уже потрачено.";

        if (spell.IsCantrip) return null;
        if (useFreeCast) return FreeCastFor(spell) is null ? "Нет бесплатного наложения этого заклинания." : null;

        if (CountsTowardSlotLimit(action) && Turn.SlotSpent) return "За ход можно потратить только одну ячейку на заклинание.";

        int level = slotLevel ?? spell.Level;
        if (level < spell.Level) return "Ячейка ниже уровня заклинания.";
        if (Spellcasting.Slot(level) is not { Current: > 0 }) return "Нет свободных ячеек этого уровня.";
        return null;
    }

    /// <summary>
    /// Наложить заклинание. Заговор ячейку не тратит; остальные тратят ячейку уровня не ниже уровня
    /// заклинания или заряд бесплатного наложения. Заклинание с концентрацией становится новым
    /// предметом концентрации. Возвращает текст ошибки или null, если заклинание наложено.
    /// </summary>
    public string? Cast(Spell spell, int? slotLevel = null, bool useFreeCast = false)
    {
        var error = CastError(spell, slotLevel, useFreeCast);
        if (error is not null) return error;

        var action = spell.CastingAction;
        if (!spell.IsCantrip)
        {
            if (useFreeCast)
            {
                FreeCastFor(spell)!.Use();
            }
            else
            {
                Spellcasting!.SpendSlot(slotLevel ?? spell.Level);
                if (CountsTowardSlotLimit(action)) Turn.SlotSpent = true;
            }
        }
        if (action is ActionKind kind) Turn.Use(kind);

        // Новое заклинание с концентрацией прерывает предыдущее: держать два одновременно нельзя.
        if (spell.RequiresConcentration)
        {
            DropConcentration();
            Concentration.Start(spell.Id);
        }
        if (spell.RequiresConcentration || spell.HasBonus)
        {
            ActiveEffects.RemoveAll(e => e.SourceId == spell.Id);
            ActiveEffects.Add(new ActiveEffect
            {
                Name = spell.Name,
                Description = spell.Description,
                SourceId = spell.Id,
                IsConcentration = spell.RequiresConcentration,
                DurationMinutes = spell.DurationMinutes,
                ArmorClassBonus = spell.ArmorClassBonus,
                AttackDie = spell.AttackDie,
                SaveDie = spell.SaveDie,
            });
        }
        return null;
    }

    /// <summary>Снять концентрацию вместе с эффектами, которые на ней держатся.</summary>
    public void DropConcentration()
    {
        Concentration.Stop();
        ActiveEffects.RemoveAll(e => e.IsConcentration);
    }

    // Ограничение действует в пределах одного хода, а реакция обычно приходится на чужой ход,
    // сброс же происходит только в начале своего. Поэтому реакции под ограничение не подпадают.
    private static bool CountsTowardSlotLimit(ActionKind? action) =>
        action is ActionKind.Action or ActionKind.BonusAction;

    // --- Копирование ---

    /// <summary>
    /// Копия со всем текущим состоянием и новыми идентификаторами: части хранятся по своим Id,
    /// поэтому с прежними копию нельзя было бы сохранить рядом с оригиналом.
    /// </summary>
    public Character Duplicate(DateTime updatedAt)
    {
        // Через JSON, чтобы новые части персонажа не приходилось помнить здесь.
        var copy = JsonSerializer.Deserialize<Character>(JsonSerializer.Serialize(this))!;
        copy.Id = Guid.NewGuid();
        copy.Name = Name + " (копия)";
        copy.UpdatedAt = updatedAt;

        foreach (var piece in copy.Armor) piece.Id = Guid.NewGuid();
        foreach (var item in copy.Items) item.Id = Guid.NewGuid();
        foreach (var feature in copy.Features) feature.Id = Guid.NewGuid();
        foreach (var weapon in copy.Weapons) weapon.Id = Guid.NewGuid();
        foreach (var entry in copy.Journal) entry.Id = Guid.NewGuid();

        var newResourceIds = new Dictionary<Guid, Guid>();
        foreach (var resource in copy.Resources)
        {
            newResourceIds[resource.Id] = Guid.NewGuid();
            resource.Id = newResourceIds[resource.Id];
        }

        var newActionIds = new Dictionary<Guid, Guid>();
        foreach (var action in copy.SpecialActions)
        {
            newActionIds[action.Id] = Guid.NewGuid();
            action.Id = newActionIds[action.Id];
            if (action.ResourceId is Guid resourceId) action.ResourceId = newResourceIds[resourceId];
        }

        foreach (var effect in copy.ActiveEffects)
        {
            effect.Id = Guid.NewGuid();
            if (effect.SourceId is Guid sourceId && newActionIds.TryGetValue(sourceId, out var newSourceId))
            {
                effect.SourceId = newSourceId;
            }
        }
        return copy;
    }

    // --- Допустимость ---

    /// <summary>
    /// Проверить, что персонаж не нарушает правил. Пустой список — всё в порядке. Нужна серверу,
    /// который не доверяет присланным данным, и форме редактора перед сохранением.
    /// </summary>
    public List<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(Name)) errors.Add("У персонажа должно быть имя.");
        if (Level is < MinLevel or > MaxLevel) errors.Add($"Уровень должен быть от {MinLevel} до {MaxLevel}.");

        foreach (var type in Enum.GetValues<AbilityType>())
        {
            int score = Abilities.Get(type).Score;
            if (score is < 1 or > 30) errors.Add($"Характеристика {type} должна быть от 1 до 30.");
        }

        if (HitPoints.Max < 1) errors.Add("Максимум хитов должен быть больше нуля.");
        if (HitPoints.Current < 0 || HitPoints.Current > HitPoints.Max) errors.Add("Текущие хиты должны быть от 0 до максимума.");
        if (HitPoints.Temp < 0) errors.Add("Временные хиты не могут быть отрицательными.");

        if (DeathSaves.Successes is < 0 or > DeathSaves.Limit || DeathSaves.Failures is < 0 or > DeathSaves.Limit)
            errors.Add("Спасброски от смерти должны быть от 0 до 3.");

        foreach (var resource in Resources)
        {
            if (string.IsNullOrWhiteSpace(resource.Name)) errors.Add("У ресурса должно быть название.");
            if (resource.Current < 0 || resource.Current > resource.Max)
                errors.Add($"Ресурс «{resource.Name}»: текущее значение должно быть от 0 до максимума.");
        }

        if (Defenses.GroupBy(d => d.DamageType).Any(g => g.Count() > 1))
            errors.Add("На один тип урона допускается только одна защита.");

        if (SkillProficiencies.Distinct().Count() != SkillProficiencies.Count || SkillExpertise.Distinct().Count() != SkillExpertise.Count)
            errors.Add("Навык не может быть отмечен дважды.");
        if (SkillExpertise.Except(SkillProficiencies).Any())
            errors.Add("Компетентность возможна только в навыке, которым персонаж владеет.");
        if (!Coins.IsValid) errors.Add(CoinsOutOfRange);
        if (ToolProficiencies.Concat(Languages).Concat(WeaponMasteries).Any(string.IsNullOrWhiteSpace))
            errors.Add("В списках инструментов, языков и мастерства оружия не должно быть пустых строк.");

        if (AttacksPerAction < 1) errors.Add("Атак за действие должно быть не меньше одной.");
        if (CarriedItems().Any(item => string.IsNullOrWhiteSpace(item.Name))) errors.Add("У каждого предмета должно быть название.");
        if (CarriedItems().Any(item => item.Quantity is < 1 or > MaxItemQuantity)) errors.Add($"Количество предмета должно быть от 1 до {MaxItemQuantity}.");
        if (CarriedItems().Any(item => item.Weight is < 0 or > MaxItemWeight)) errors.Add($"Вес предмета должен быть от 0 до {MaxItemWeight} фунтов.");
        if (Armor.Any(piece => piece.ArmorClass is < 0 or > MaxArmorValue)) errors.Add($"Класс брони доспеха должен быть от 0 до {MaxArmorValue}.");
        if (Armor.Count(piece => piece.IsEquipped && piece.Kind == ArmorKind.Body) > 1) errors.Add("Надеть можно только один доспех.");
        if (Armor.Count(piece => piece.IsEquipped && piece.Kind == ArmorKind.Shield) > 1) errors.Add("В руке может быть только один щит.");
        if (AttunedCount > MaxAttunedItems) errors.Add($"Настроиться можно не больше чем на {MaxAttunedItems} предмета.");
        if (ActiveEffects.Any(e => string.IsNullOrWhiteSpace(e.Name))) errors.Add("У эффекта должно быть название.");
        ValidateNotes(errors);

        foreach (var action in SpecialActions)
        {
            if (string.IsNullOrWhiteSpace(action.Name)) errors.Add("У особого действия должно быть название.");
            if (action.Cost < 0) errors.Add($"Действие «{action.Name}»: стоимость не может быть отрицательной.");
            if (action.ResourceId is Guid id && Resource(id) is null)
                errors.Add($"Действие «{action.Name}» ссылается на ресурс, которого нет.");
        }

        if (Resources.Any(r => r.FreeSpellId is Guid id && (Spellcasting is null || !Spellcasting.KnownSpellIds.Contains(id))))
            errors.Add("Ресурс накладывает заклинание, которого персонаж не знает.");

        if (Spellcasting is not null)
        {
            foreach (var slot in Spellcasting.SlotLevels)
            {
                if (slot.Level is < 1 or > 9) errors.Add("Уровень ячеек должен быть от 1 до 9.");
                if (slot.Current < 0 || slot.Current > slot.Max) errors.Add($"Ячейки {slot.Level} уровня: текущее значение должно быть от 0 до максимума.");
            }
            if (Spellcasting.SlotLevels.GroupBy(s => s.Level).Any(g => g.Count() > 1))
                errors.Add("Каждый уровень ячеек должен встречаться один раз.");
            if (Spellcasting.PreparedLimit < 0) errors.Add("Лимит подготовленных заклинаний не может быть отрицательным.");
            if (Spellcasting.PreparedSpellIds.Except(Spellcasting.KnownSpellIds).Any())
                errors.Add("Подготовить можно только известное заклинание.");
        }

        // Требует ли заклинание концентрации, знает только справочник; здесь проверяем, что оно хотя бы известно.
        if (Concentration.SpellId is Guid spellId &&
            (Spellcasting is null || !Spellcasting.KnownSpellIds.Contains(spellId)))
            errors.Add("Концентрация держится на заклинании, которого персонаж не знает.");

        return errors;
    }

    /// <summary>
    /// Проверить заклинания персонажа по справочнику: все известные заклинания существуют, а
    /// концентрация держится только на заклинании, которое её требует. Отдельно от Validate,
    /// потому что справочник есть у сервера, а не у самого персонажа.
    /// </summary>
    public List<string> ValidateSpells(IReadOnlyDictionary<Guid, Spell> catalog)
    {
        var errors = new List<string>();

        if (Spellcasting is not null && Spellcasting.KnownSpellIds.Any(id => !catalog.ContainsKey(id)))
            errors.Add("Среди известных заклинаний есть такие, которых нет в справочнике.");

        if (Concentration.SpellId is Guid spellId &&
            catalog.TryGetValue(spellId, out var spell) && !spell.RequiresConcentration)
            errors.Add($"Заклинание «{spell.Name}» не требует концентрации.");

        return errors;
    }
}
