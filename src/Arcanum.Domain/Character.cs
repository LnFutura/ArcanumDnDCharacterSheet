namespace Arcanum.Domain;

/// <summary>
/// Персонаж — корень агрегата: все его части (хиты, характеристики, ресурсы, защиты, колдовство)
/// меняются только через его методы и сохраняются вместе с ним.
/// </summary>
public class Character
{
    public const int MinLevel = 1;
    public const int MaxLevel = 20;

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Race { get; set; } = "";
    public string CharacterClass { get; set; } = "";
    public string? Subclass { get; set; }
    public int Level { get; set; } = MinLevel;
    public int HitDie { get; set; } = 8;
    public int ArmorClass { get; set; } = 10;
    public int Speed { get; set; } = 30;

    // Время последней правки в UTC: при синхронизации побеждает более поздняя копия.
    public DateTime UpdatedAt { get; set; }

    public Abilities Abilities { get; set; } = new();
    public HitPoints HitPoints { get; set; } = new();
    public DeathSaves DeathSaves { get; set; } = new();
    public Concentration Concentration { get; set; } = new();
    public Spellcasting? Spellcasting { get; set; }
    public List<Resource> Resources { get; set; } = [];
    public List<Feature> Features { get; set; } = [];
    public List<Defense> Defenses { get; set; } = [];

    // --- Производные значения: не хранятся, считаются из базы ---

    /// <summary>Бонус мастерства по уровню: 1–4 → +2, 5–8 → +3, 9–12 → +4, 13–16 → +5, 17–20 → +6.</summary>
    public int ProficiencyBonus => 2 + (Level - 1) / 4;

    public int Initiative => Abilities.Dexterity.Modifier;

    public int SavingThrow(AbilityType ability)
    {
        var score = Abilities.Get(ability);
        return score.Modifier + (score.IsSaveProficient ? ProficiencyBonus : 0);
    }

    /// <summary>Сложность спасброска от заклинаний: 8 + мастерство + модификатор заклинательной характеристики.</summary>
    public int? SpellSaveDc => Spellcasting is null ? null : 8 + SpellAttackBonus;

    public int? SpellAttackBonus =>
        Spellcasting is null ? null : ProficiencyBonus + Abilities.Get(Spellcasting.Ability).Modifier;

    // --- Хиты ---

    /// <summary>Нанести урон с учётом защиты от его типа; дальше хиты сами списывают временные первыми.</summary>
    public void TakeDamage(int amount, DamageType? type = null)
    {
        int damage = Math.Max(0, amount);
        var defense = type is null ? null : Defenses.FirstOrDefault(d => d.DamageType == type);
        if (defense is not null)
        {
            damage = defense.Apply(damage);
        }
        HitPoints.TakeDamage(damage);
    }

    /// <summary>Лечение. Подъём с нуля возвращает сознание, поэтому спасброски от смерти сбрасываются.</summary>
    public void Heal(int amount)
    {
        bool wasDown = HitPoints.Current == 0;
        HitPoints.Heal(amount);
        if (wasDown && HitPoints.Current > 0)
        {
            DeathSaves.Reset();
        }
    }

    // --- Ресурсы и отдых ---

    public Resource? Resource(Guid id) => Resources.FirstOrDefault(r => r.Id == id);

    public void ShortRest()
    {
        foreach (var resource in Resources.Where(r => r.Recharge == RechargeType.ShortRest))
        {
            resource.RestoreAll();
        }
    }

    /// <summary>Долгий отдых включает короткий: восстанавливается всё, концентрация и спасброски сбрасываются.</summary>
    public void LongRest()
    {
        HitPoints.Current = HitPoints.Max;
        HitPoints.Temp = 0;
        Spellcasting?.RestoreAllSlots();
        foreach (var resource in Resources)
        {
            resource.RestoreAll();
        }
        Concentration.Stop();
        DeathSaves.Reset();
    }

    // --- Заклинания ---

    /// <summary>
    /// Наложить заклинание. Заговор ячейку не тратит; остальные тратят ячейку уровня не ниже уровня
    /// заклинания. Заклинание с концентрацией становится новым предметом концентрации.
    /// Возвращает текст ошибки или null, если заклинание наложено.
    /// </summary>
    public string? Cast(Spell spell, int? slotLevel = null)
    {
        if (Spellcasting is null) return "Персонаж не владеет колдовством.";
        if (!Spellcasting.KnownSpellIds.Contains(spell.Id)) return "Персонаж не знает этого заклинания.";

        if (!spell.IsCantrip)
        {
            int level = slotLevel ?? spell.Level;
            if (level < spell.Level) return "Ячейка ниже уровня заклинания.";
            if (!Spellcasting.SpendSlot(level)) return "Нет свободных ячеек этого уровня.";
        }

        // Новое заклинание с концентрацией прерывает предыдущее: держать два одновременно нельзя.
        if (spell.RequiresConcentration)
        {
            Concentration.Start(spell.Id);
        }
        return null;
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

        if (Spellcasting is not null)
        {
            foreach (var slot in Spellcasting.SlotLevels)
            {
                if (slot.Level is < 1 or > 9) errors.Add("Уровень ячеек должен быть от 1 до 9.");
                if (slot.Current < 0 || slot.Current > slot.Max) errors.Add($"Ячейки {slot.Level} уровня: текущее значение должно быть от 0 до максимума.");
            }
            if (Spellcasting.SlotLevels.GroupBy(s => s.Level).Any(g => g.Count() > 1))
                errors.Add("Каждый уровень ячеек должен встречаться один раз.");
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
