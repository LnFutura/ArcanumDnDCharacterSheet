namespace Arcanum.Domain;

/// <summary>
/// Правка листа персонажа: то, что меняется между сессиями, а не во время боя. Экран «Статы» вызывает
/// эти методы, а не пишет в свойства сам: здесь проверяются границы и поддерживаются связи между частями,
/// например текущие хиты следуют за максимумом, а компетентность не остаётся без владения.
/// </summary>
public partial class Character
{
    public const int MinAbilityScore = 1;
    public const int MaxAbilityScore = 30;
    public const int MaxSpeed = 120;
    public const int MaxAttacksPerAction = 4;
    public const int MaxSpellLevel = 9;
    public const int MaxSlotsPerLevel = 9;
    public const int MaxPreparedLimit = 40;

    public static readonly IReadOnlyList<int> HitDice = [6, 8, 10, 12];

    // --- Основное ---

    public string? Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "У персонажа должно быть имя.";

        Name = name.Trim();
        return null;
    }

    public void SetOrigin(string species, string characterClass, string? subclass)
    {
        Species = species.Trim();
        CharacterClass = characterClass.Trim();
        Subclass = string.IsNullOrWhiteSpace(subclass) ? null : subclass.Trim();
    }

    public string? SetSpeed(int feet)
    {
        if (feet is < 0 or > MaxSpeed) return $"Скорость должна быть от 0 до {MaxSpeed} футов.";

        Speed = feet;
        return null;
    }

    public string? SetAttacksPerAction(int count)
    {
        if (count is < 1 or > MaxAttacksPerAction) return $"Атак за действие должно быть от 1 до {MaxAttacksPerAction}.";

        AttacksPerAction = count;
        return null;
    }

    public string? SetHitDie(int sides)
    {
        if (!HitDice.Contains(sides)) return "Кость хитов бывает к6, к8, к10 или к12.";

        HitDie = sides;
        return null;
    }

    // --- Уровень и хиты ---

    /// <summary>Сменить уровень. Бонус мастерства считается по нему сам, а хиты игрок вносит отдельно: их бросают.</summary>
    public string? SetLevel(int level)
    {
        if (level is < MinLevel or > MaxLevel) return $"Уровень должен быть от {MinLevel} до {MaxLevel}.";

        Level = level;
        return null;
    }

    /// <summary>Сколько хитов даёт новый уровень без броска: среднее кости хитов с округлением вверх и Телосложение.</summary>
    public int FixedHitPointsPerLevel => Math.Max(1, HitDie / 2 + 1 + Abilities.Constitution.Modifier);

    /// <summary>
    /// Сменить максимум хитов. Прибавка достаётся и текущим хитам: новый уровень не оставляет персонажа
    /// раненым на эту разницу. При уменьшении текущие хиты только подрезаются до нового максимума.
    /// </summary>
    public string? SetMaxHitPoints(int max)
    {
        if (max < 1) return "Максимум хитов должен быть больше нуля.";

        int gained = max - HitPoints.Max;
        HitPoints.Max = max;
        HitPoints.Current = Math.Clamp(HitPoints.Current + Math.Max(0, gained), 0, max);
        return null;
    }

    // --- Характеристики ---

    public string? SetAbilityScore(AbilityType ability, int score)
    {
        if (score is < MinAbilityScore or > MaxAbilityScore)
            return $"Характеристика должна быть от {MinAbilityScore} до {MaxAbilityScore}.";

        Abilities.Get(ability).Score = score;
        return null;
    }

    public void SetSaveProficiency(AbilityType ability, bool isProficient) =>
        Abilities.Get(ability).IsSaveProficient = isProficient;

    /// <summary>Характеристика, модификатор которой идёт ко всем спасброскам; null — такой прибавки нет.</summary>
    public void SetSaveBonusAbility(AbilityType? ability) => SaveBonusAbility = ability;

    // --- Навыки ---

    /// <summary>Отметить или снять владение. Без владения нет и компетентности, поэтому она снимается вместе с ним.</summary>
    public void SetSkillProficiency(Skill skill, bool isProficient)
    {
        if (isProficient)
        {
            if (!SkillProficiencies.Contains(skill)) SkillProficiencies.Add(skill);
            return;
        }

        SkillProficiencies.Remove(skill);
        SkillExpertise.Remove(skill);
    }

    /// <summary>Отметить или снять компетентность. Она подразумевает владение, поэтому отмечает и его.</summary>
    public void SetSkillExpertise(Skill skill, bool hasExpertise)
    {
        if (!hasExpertise)
        {
            SkillExpertise.Remove(skill);
            return;
        }

        SetSkillProficiency(skill, true);
        if (!SkillExpertise.Contains(skill)) SkillExpertise.Add(skill);
    }

    // --- Владения ---

    public string? AddTool(string name) => AddName(ToolProficiencies, name, "инструмента");

    public void RemoveTool(string name) => ToolProficiencies.Remove(name);

    public string? AddLanguage(string name) => AddName(Languages, name, "языка");

    public void RemoveLanguage(string name) => Languages.Remove(name);

    public string? AddWeaponMastery(string name) => AddName(WeaponMasteries, name, "оружия");

    public void RemoveWeaponMastery(string name) => WeaponMasteries.Remove(name);

    private static string? AddName(List<string> names, string name, string what)
    {
        if (string.IsNullOrWhiteSpace(name)) return $"Введите название {what}.";

        string trimmed = name.Trim();
        if (names.Contains(trimmed, StringComparer.OrdinalIgnoreCase)) return "Такая запись уже есть.";

        names.Add(trimmed);
        return null;
    }

    // --- Особенности и черты ---

    public string? AddFeature(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name)) return "У особенности должно быть название.";

        Features.Add(new Feature { Name = name.Trim(), Description = description.Trim() });
        return null;
    }

    public string? UpdateFeature(Guid id, string name, string description)
    {
        if (Features.FirstOrDefault(f => f.Id == id) is not { } feature) return "Такой особенности нет.";
        if (string.IsNullOrWhiteSpace(name)) return "У особенности должно быть название.";

        feature.Name = name.Trim();
        feature.Description = description.Trim();
        return null;
    }

    public void RemoveFeature(Guid id) => Features.RemoveAll(f => f.Id == id);

    // --- Умения класса ---

    /// <summary>
    /// Добавить умение класса: действие для экрана «Бой» и запас, который оно тратит. Одного запаса
    /// мало: боевой экран показывает действия, и счётчик без действия было бы негде потратить.
    /// supply 0 — умение без запаса. Возвращает текст ошибки или null.
    /// </summary>
    public string? AddClassAbility(string name, string description, ActionKind? kind, int supply, RechargeType recharge, bool isHealing)
    {
        if (string.IsNullOrWhiteSpace(name)) return "У умения должно быть название.";
        if (supply < 0) return "Запас не может быть отрицательным.";
        if (isHealing && supply == 0) return "Лечению нужен запас.";

        Resource? resource = null;
        if (supply > 0)
        {
            resource = new Resource { Name = name.Trim(), Current = supply, Max = supply, Recharge = recharge };
            Resources.Add(resource);
        }

        SpecialActions.Add(new SpecialAction
        {
            Name = name.Trim(),
            Description = description.Trim(),
            Icon = isHealing ? "✚" : "✶",
            Kind = kind,
            ResourceId = resource?.Id,
            IsHealing = isHealing,
        });
        return null;
    }

    /// <summary>Изменить запас. Прибавка к максимуму достаётся и остатку, как у хитов.</summary>
    public string? UpdateResource(Guid id, string name, int max, RechargeType recharge)
    {
        if (Resource(id) is not { } resource) return "Такого запаса нет.";
        if (string.IsNullOrWhiteSpace(name)) return "У запаса должно быть название.";
        if (max < 1) return "Запас должен быть больше нуля.";

        int gained = max - resource.Max;
        resource.Name = name.Trim();
        resource.Max = max;
        resource.Current = Math.Clamp(resource.Current + Math.Max(0, gained), 0, max);
        resource.Recharge = recharge;
        return null;
    }

    /// <summary>Убрать запас вместе с действиями, которые его тратят, и их эффектами: без запаса они не работают.</summary>
    public void RemoveResource(Guid id)
    {
        foreach (var action in SpecialActions.Where(a => a.ResourceId == id).ToList())
        {
            RemoveSpecialAction(action.Id);
        }
        Resources.RemoveAll(r => r.Id == id);
    }

    public string? UpdateSpecialAction(Guid id, string name, string description, ActionKind? kind)
    {
        if (SpecialActions.FirstOrDefault(a => a.Id == id) is not { } action) return "Такого умения нет.";
        if (string.IsNullOrWhiteSpace(name)) return "У умения должно быть название.";

        action.Name = name.Trim();
        action.Description = description.Trim();
        action.Kind = kind;
        return null;
    }

    public void RemoveSpecialAction(Guid id)
    {
        SpecialActions.RemoveAll(a => a.Id == id);
        ActiveEffects.RemoveAll(e => e.SourceId == id);
    }

    // --- Колдовство ---

    /// <summary>
    /// Убрать колдовство. Сначала нужно убрать заклинания: иначе вместе с ним молча пропал бы весь их список.
    /// </summary>
    public string? StopSpellcasting()
    {
        if (Spellcasting is null) return null;
        if (Spellcasting.KnownSpellIds.Count > 0) return "Сначала уберите заклинания на экране «Магия».";

        DropConcentration();
        Spellcasting = null;
        return null;
    }

    public string? SetSpellcastingAbility(AbilityType ability)
    {
        if (Spellcasting is null) return NoSpellcasting;

        Spellcasting.Ability = ability;
        return null;
    }

    /// <summary>
    /// Задать число ячеек уровня. 0 убирает уровень. Прибавка достаётся и остатку: новые ячейки не потрачены.
    /// </summary>
    public string? SetSpellSlots(int level, int max)
    {
        if (Spellcasting is null) return NoSpellcasting;
        if (level is < 1 or > MaxSpellLevel) return $"Уровень ячеек должен быть от 1 до {MaxSpellLevel}.";
        if (max is < 0 or > MaxSlotsPerLevel) return $"Ячеек одного уровня должно быть от 0 до {MaxSlotsPerLevel}.";

        var slot = Spellcasting.Slot(level);
        if (max == 0)
        {
            if (slot is not null) Spellcasting.SlotLevels.Remove(slot);
            return null;
        }

        if (slot is null)
        {
            Spellcasting.SlotLevels.Add(new SpellSlotLevel { Level = level, Current = max, Max = max });
            Spellcasting.SlotLevels.Sort((a, b) => a.Level.CompareTo(b.Level));
            return null;
        }

        int gained = max - slot.Max;
        slot.Max = max;
        slot.Current = Math.Clamp(slot.Current + Math.Max(0, gained), 0, max);
        return null;
    }

    public string? SetSlotsOnShortRest(bool restores)
    {
        if (Spellcasting is null) return NoSpellcasting;

        Spellcasting.RestoresSlotsOnShortRest = restores;
        return null;
    }

    /// <summary>
    /// Задать, сколько заклинаний можно держать подготовленными; 0 отключает учёт. Ниже числа уже
    /// отмеченных опустить нельзя: какие из них снять, решает игрок.
    /// </summary>
    public string? SetPreparedLimit(int limit)
    {
        if (Spellcasting is null) return NoSpellcasting;
        if (limit is < 0 or > MaxPreparedLimit) return $"Лимит должен быть от 0 до {MaxPreparedLimit}.";
        if (limit > 0 && Spellcasting.PreparedSpellIds.Count > limit)
            return $"Подготовлено уже {Spellcasting.PreparedSpellIds.Count}: сначала снимите лишние отметки на экране «Магия».";

        Spellcasting.PreparedLimit = limit;
        return null;
    }

    /// <summary>
    /// Можно ли сейчас накладывать заклинание. Заговоры готовы всегда, как и заклинание, которое
    /// умение накладывает без ячейки. Пока лимит не задан, готово всё известное.
    /// </summary>
    public bool IsPrepared(Spell spell) =>
        Spellcasting is { } casting
        && casting.KnownSpellIds.Contains(spell.Id)
        && (spell.IsCantrip
            || !casting.TracksPrepared
            || casting.PreparedSpellIds.Contains(spell.Id)
            || IsAlwaysPrepared(spell.Id));

    /// <summary>Заклинание даёт умение: оно готово всегда и в лимит не входит, как Божественная кара у паладина.</summary>
    public bool IsAlwaysPrepared(Guid spellId) => Resources.Any(r => r.FreeSpellId == spellId);

    /// <summary>Отметить заклинание подготовленным или снять отметку. Возвращает текст ошибки или null.</summary>
    public string? SetPrepared(Spell spell, bool isPrepared)
    {
        if (Spellcasting is not { } casting) return NoSpellcasting;
        if (!casting.KnownSpellIds.Contains(spell.Id)) return "Персонаж не знает этого заклинания.";
        if (spell.IsCantrip) return "Заговоры готовы всегда.";
        if (IsAlwaysPrepared(spell.Id)) return "Это заклинание готово всегда: его даёт умение.";

        if (!isPrepared)
        {
            casting.PreparedSpellIds.Remove(spell.Id);
            if (Concentration.SpellId == spell.Id) DropConcentration();
            return null;
        }

        if (casting.PreparedSpellIds.Contains(spell.Id)) return null;
        if (casting.TracksPrepared && casting.PreparedSpellIds.Count >= casting.PreparedLimit)
            return $"Подготовлено уже {casting.PreparedSpellIds.Count} из {casting.PreparedLimit}: сначала снимите отметку с другого.";

        casting.PreparedSpellIds.Add(spell.Id);
        return null;
    }

    private const string NoSpellcasting = "Персонаж не владеет колдовством.";
}
