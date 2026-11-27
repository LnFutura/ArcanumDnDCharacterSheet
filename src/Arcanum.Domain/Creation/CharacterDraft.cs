using System.Text.Json.Serialization;

namespace Arcanum.Domain.Creation;

/// <summary>
/// Черновик нового персонажа 1 уровня: выборы игрока в мастере создания и правила, по которым из них
/// получается персонаж. Шаги проходятся в любом порядке, поэтому выбор, потерявший смысл после смены
/// класса, предыстории или вида, сбрасывается здесь же. Хранятся только выборы: всё остальное
/// считается из них и справочника, так что черновик можно сохранить на устройстве и продолжить позже.
/// </summary>
public class CharacterDraft
{
    public const string CustomBackgroundId = "custom";

    private static readonly AbilityType[] AllAbilities = Enum.GetValues<AbilityType>();
    private static readonly Skill[] AllSkills = Enum.GetValues<Skill>();

    // --- Выборы игрока ---

    public string? ClassId { get; set; }
    public string? BackgroundId { get; set; }
    public CustomBackground Custom { get; set; } = new();
    public string? SpeciesId { get; set; }
    public string? LineageId { get; set; }

    /// <summary>Языки сверх Общего.</summary>
    public List<string> Languages { get; set; } = [];

    public AbilityMethod Method { get; set; }

    /// <summary>Какое по счёту значение из набора или бросков досталось характеристике. Порядок как в AbilityType.</summary>
    public int?[] Assigned { get; set; } = new int?[6];

    public int?[] Rolls { get; set; } = new int?[6];
    public int[] Bought { get; set; } = [8, 8, 8, 8, 8, 8];

    /// <summary>Прибавки предыстории: +1 к каждой из трёх характеристик вместо +2 и +1.</summary>
    public bool SpreadsBonus { get; set; }

    public AbilityType? PlusTwo { get; set; }
    public AbilityType? PlusOne { get; set; }

    public List<Skill> ClassSkills { get; set; } = [];
    public Skill? SpeciesSkill { get; set; }

    /// <summary>Идентификаторы оружия из справочника.</summary>
    public List<string> WeaponMasteries { get; set; } = [];

    /// <summary>Номер стартового набора класса; null — золото вместо набора.</summary>
    public int? ClassKit { get; set; } = 0;

    public bool TakesBackgroundGold { get; set; }

    public string Name { get; set; } = "";
    public string? Alignment { get; set; }
    public string Appearance { get; set; } = "";
    public string Biography { get; set; } = "";

    // --- Что выбрано, по справочнику ---

    [JsonIgnore]
    public ClassOption? Class => CreationCatalog.FindClass(ClassId);

    [JsonIgnore]
    public SpeciesOption? Species => CreationCatalog.FindSpecies(SpeciesId);

    [JsonIgnore]
    public LineageOption? Lineage => Species?.Lineages.FirstOrDefault(l => l.Id == LineageId);

    [JsonIgnore]
    public bool IsCustomBackground => BackgroundId == CustomBackgroundId;

    /// <summary>Недозаполненная своя предыстория считается невыбранной: прибавки и навыки от неё брать рано.</summary>
    [JsonIgnore]
    public BackgroundOption? Background =>
        !IsCustomBackground ? CreationCatalog.FindBackground(BackgroundId)
        : Custom.Missing() is null ? Custom.ToOption()
        : null;

    [JsonIgnore]
    public StartingKit? Kit =>
        Class is { } cls && ClassKit is int index && index >= 0 && index < cls.Kits.Length ? cls.Kits[index] : null;

    [JsonIgnore]
    public StartingKit? BackgroundKit => TakesBackgroundGold ? null : Background?.Kit;

    // --- Характеристики ---

    /// <summary>Значения, которые раскладываются по характеристикам: стандартный набор или введённые броски.</summary>
    [JsonIgnore]
    public IReadOnlyList<int?> Pool =>
        Method == AbilityMethod.Rolled ? Rolls : [.. CreationCatalog.StandardArray.Select(value => (int?)value)];

    /// <summary>Значение до прибавок предыстории; null — ещё не назначено.</summary>
    public int? BaseScore(AbilityType ability)
    {
        if (Method == AbilityMethod.PointBuy) return Bought[(int)ability];
        return Assigned[(int)ability] is int slot && slot >= 0 && slot < Pool.Count ? Pool[slot] : null;
    }

    public int Bonus(AbilityType ability)
    {
        if (Background is not { } background || !background.Abilities.Contains(ability)) return 0;
        if (SpreadsBonus) return 1;
        return (PlusTwo == ability ? 2 : 0) + (PlusOne == ability ? 1 : 0);
    }

    public int? Score(AbilityType ability) =>
        BaseScore(ability) is int score ? Math.Min(CreationCatalog.MaxStartingScore, score + Bonus(ability)) : null;

    public int? Modifier(AbilityType ability) =>
        Score(ability) is int score ? new AbilityScore { Score = score }.Modifier : null;

    [JsonIgnore]
    public int PointsLeft => CreationCatalog.PointBudget - Bought.Sum(CreationCatalog.PointCost);

    // --- Числа будущего персонажа: их же показывает мини-карточка мастера ---

    /// <summary>Хиты 1 уровня: наибольшее значение кости хитов и модификатор Телосложения.</summary>
    [JsonIgnore]
    public int? HitPoints => Class is { } cls
        ? Math.Max(1, cls.HitDie + (Modifier(AbilityType.Constitution) ?? 0) + (Species?.HitPointsPerLevel ?? 0))
        : null;

    [JsonIgnore]
    public int? ArmorClass
    {
        get
        {
            if (Class is null) return null;
            var parts = ArmorParts();
            return parts.Count > 0 ? parts.Sum(p => p.Value) : 10 + (Modifier(AbilityType.Dexterity) ?? 0);
        }
    }

    [JsonIgnore]
    public int? Speed => Lineage?.Speed ?? Species?.Speed;

    [JsonIgnore]
    public int Gold
    {
        get
        {
            int fromClass = Class is { } cls ? Kit?.Gold ?? cls.GoldInsteadOfKit : 0;
            int fromBackground = Background is null ? 0 : BackgroundKit?.Gold ?? BackgroundOption.GoldInsteadOfKit;
            return fromClass + fromBackground;
        }
    }

    // --- Навыки и мастерство ---

    /// <summary>
    /// Навыки своей предыстории считаются занятыми сразу, как отмечены, а не когда она заполнена целиком:
    /// иначе тот же навык успели бы взять у класса, и после дозаполнения он оказался бы у персонажа дважды.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<Skill> BackgroundSkills => IsCustomBackground ? Custom.Skills : Background?.Skills ?? [];

    [JsonIgnore]
    public IReadOnlyList<Skill> ClassSkillOptions =>
        Class is not { } cls ? [] : cls.SkillOptions.Length > 0 ? cls.SkillOptions : AllSkills;

    [JsonIgnore]
    public IReadOnlyList<Skill> SpeciesSkillOptions =>
        Species?.SkillChoice is not { } choice ? [] : choice.Options.Length > 0 ? choice.Options : AllSkills;

    /// <summary>Все навыки будущего персонажа: от предыстории, вида и класса.</summary>
    [JsonIgnore]
    public IReadOnlyList<Skill> Skills
    {
        get
        {
            var skills = new List<Skill>(BackgroundSkills);
            if (SpeciesSkill is Skill fromSpecies) skills.Add(fromSpecies);
            skills.AddRange(ClassSkills);
            return skills;
        }
    }

    /// <summary>Навык уже дан предысторией или видом: среди навыков класса его выбрать нельзя.</summary>
    public bool IsGivenBeforeClass(Skill skill) => BackgroundSkills.Contains(skill) || SpeciesSkill == skill;

    /// <summary>Навык уже дан предысторией или классом: навыком от вида его взять нельзя.</summary>
    public bool IsGivenBeforeSpecies(Skill skill) => BackgroundSkills.Contains(skill) || ClassSkills.Contains(skill);

    [JsonIgnore]
    public IReadOnlyList<WeaponOption> MasteryOptions =>
        Class is { } cls ? [.. CreationCatalog.Weapons.Where(cls.CanMaster)] : [];

    // --- Готовность ---

    /// <summary>
    /// Чего не хватает на шаге, со строчной буквы для подписи «Нужно: …»; null — шаг заполнен.
    /// </summary>
    public string? Missing(CreationStep step) => step switch
    {
        CreationStep.Class => Class is null ? "выберите класс" : null,
        CreationStep.Background => MissingBackground(),
        CreationStep.Species => MissingSpecies(),
        CreationStep.Abilities => MissingAbilities(),
        CreationStep.ClassChoices => MissingClassChoices(),
        CreationStep.Equipment => Class is null ? "сначала выберите класс" : null,
        CreationStep.Details =>
            string.IsNullOrWhiteSpace(Name) ? "введите имя"
            : Alignment is null ? "выберите мировоззрение"
            : null,
        _ => null,
    };

    [JsonIgnore]
    public bool IsComplete => Enum.GetValues<CreationStep>().All(step => Missing(step) is null);

    private string? MissingBackground() =>
        IsCustomBackground ? Custom.Missing()
        : Background is null ? "выберите предысторию"
        : null;

    private string? MissingSpecies()
    {
        if (Species is not { } species) return "выберите вид";
        if (species.Lineages.Length > 0 && Lineage is null) return $"выберите: {species.LineageLabel!.ToLowerInvariant()}";

        int languagesLeft = CreationCatalog.ExtraLanguages - Languages.Count;
        return languagesLeft > 0 ? $"языки: выберите ещё {languagesLeft}" : null;
    }

    private string? MissingAbilities()
    {
        if (Method == AbilityMethod.PointBuy)
        {
            if (PointsLeft < 0) return $"потрачено больше {CreationCatalog.PointBudget} очков";
        }
        else
        {
            if (Method == AbilityMethod.Rolled && Rolls.Any(roll => roll is null))
                return $"введите шесть бросков от {CreationCatalog.MinRolledScore} до {CreationCatalog.MaxRolledScore}";

            // Каждое значение достаётся ровно одной характеристике.
            bool isSpread = AllAbilities.All(a => BaseScore(a) is not null) && Assigned.Distinct().Count() == Assigned.Length;
            if (!isSpread) return "распределите все шесть значений";
        }

        if (Background is not { } background) return "сначала выберите предысторию: она даёт прибавки";
        if (SpreadsBonus) return null;

        bool isChosen = PlusTwo is AbilityType two && PlusOne is AbilityType one && two != one
            && background.Abilities.Contains(two) && background.Abilities.Contains(one);
        return isChosen ? null : "распределите прибавки предыстории";
    }

    private string? MissingClassChoices()
    {
        if (Class is not { } cls) return "сначала выберите класс";

        int skillsLeft = cls.SkillCount - ClassSkills.Count;
        if (skillsLeft > 0) return $"навыки класса: выберите ещё {skillsLeft}";
        if (Species?.SkillChoice is not null && SpeciesSkill is null) return "навык от вида: выберите один";

        int masteriesLeft = cls.WeaponMasteryCount - WeaponMasteries.Count;
        return masteriesLeft > 0 ? $"мастерство оружия: выберите ещё {masteriesLeft}" : null;
    }

    // --- Выбор ---

    /// <summary>
    /// Сменить класс. Навыки, мастерство и набор зависят от класса и сбрасываются.
    /// true — были сброшены уже сделанные выборы: об этом стоит сказать игроку.
    /// </summary>
    public bool ChooseClass(string id)
    {
        if (id == ClassId || CreationCatalog.FindClass(id) is null) return false;

        bool hadChoices = ClassSkills.Count > 0 || WeaponMasteries.Count > 0;
        ClassId = id;
        ClassSkills.Clear();
        WeaponMasteries.Clear();
        ClassKit = 0;
        return hadChoices;
    }

    /// <summary>Сменить предысторию: от неё зависят прибавки, а её навыки нельзя выбрать повторно.</summary>
    public void ChooseBackground(string id)
    {
        if (id == BackgroundId) return;
        if (id != CustomBackgroundId && CreationCatalog.FindBackground(id) is null) return;

        BackgroundId = id;
        PlusTwo = null;
        PlusOne = null;
        TakesBackgroundGold = false;
        DropSkillsGivenByBackground();
    }

    public void ToggleCustomAbility(AbilityType ability)
    {
        Toggle(Custom.Abilities, ability, CustomBackground.AbilityCount);
        if (PlusTwo is AbilityType two && !Custom.Abilities.Contains(two)) PlusTwo = null;
        if (PlusOne is AbilityType one && !Custom.Abilities.Contains(one)) PlusOne = null;
    }

    public void ToggleCustomSkill(Skill skill)
    {
        Toggle(Custom.Skills, skill, CustomBackground.SkillCount);
        DropSkillsGivenByBackground();
    }

    public void ChooseSpecies(string id)
    {
        if (id == SpeciesId || CreationCatalog.FindSpecies(id) is null) return;

        SpeciesId = id;
        LineageId = null;
        SpeciesSkill = null;
    }

    public void ChooseLineage(string id)
    {
        if (Species?.Lineages.Any(l => l.Id == id) == true) LineageId = id;
    }

    public void ToggleLanguage(string language)
    {
        if (CreationCatalog.Languages.Contains(language)) Toggle(Languages, language, CreationCatalog.ExtraLanguages);
    }

    /// <summary>Сменить способ. Раскладка сбрасывается: номера значений относятся к прежнему набору.</summary>
    public void SetMethod(AbilityMethod method)
    {
        if (method == Method) return;
        Method = method;
        Array.Clear(Assigned);
    }

    /// <summary>
    /// Отдать характеристике значение из набора. Занятое значение меняется местами с прежним,
    /// повторное нажатие на своё снимает его.
    /// </summary>
    public void Assign(AbilityType ability, int slot)
    {
        if (slot < 0 || slot >= Pool.Count || Pool[slot] is null) return;

        int index = (int)ability;
        if (Assigned[index] == slot)
        {
            Assigned[index] = null;
            return;
        }

        int holder = Array.IndexOf(Assigned, slot);
        if (holder >= 0) Assigned[holder] = Assigned[index];
        Assigned[index] = slot;
    }

    /// <summary>Записать бросок. Значение вне диапазона трёх костей стирает его.</summary>
    public void SetRoll(int index, int? value)
    {
        if (index < 0 || index >= Rolls.Length) return;
        Rolls[index] = value is >= CreationCatalog.MinRolledScore and <= CreationCatalog.MaxRolledScore ? value : null;
    }

    /// <summary>Купить или вернуть одно значение за очки. Сверх бюджета купить нельзя.</summary>
    public void Buy(AbilityType ability, int delta)
    {
        int current = Bought[(int)ability];
        int next = Math.Clamp(current + delta, CreationCatalog.MinBoughtScore, CreationCatalog.MaxBoughtScore);
        if (CreationCatalog.PointCost(next) - CreationCatalog.PointCost(current) > PointsLeft) return;

        Bought[(int)ability] = next;
    }

    public void SetPlusTwo(AbilityType ability)
    {
        if (Background?.Abilities.Contains(ability) != true) return;
        PlusTwo = ability;
        if (PlusOne == ability) PlusOne = null;
    }

    public void SetPlusOne(AbilityType ability)
    {
        if (Background?.Abilities.Contains(ability) != true || PlusTwo == ability) return;
        PlusOne = ability;
    }

    public void ToggleClassSkill(Skill skill)
    {
        if (Class is not { } cls || !cls.OffersSkill(skill) || IsGivenBeforeClass(skill)) return;
        Toggle(ClassSkills, skill, cls.SkillCount);
    }

    public void ChooseSpeciesSkill(Skill skill)
    {
        if (Species?.SkillChoice?.Offers(skill) != true || IsGivenBeforeSpecies(skill)) return;
        SpeciesSkill = SpeciesSkill == skill ? null : skill;
    }

    public void ToggleMastery(string weaponId)
    {
        if (Class is not { } cls || CreationCatalog.FindWeapon(weaponId) is not { } weapon || !cls.CanMaster(weapon)) return;
        Toggle(WeaponMasteries, weaponId, cls.WeaponMasteryCount);
    }

    /// <summary>Выбрать стартовый набор класса по номеру; null — взять золото.</summary>
    public void ChooseKit(int? index)
    {
        if (index is null || (Class is { } cls && index >= 0 && index < cls.Kits.Length)) ClassKit = index;
    }

    // --- Подсказки ---

    /// <summary>
    /// Разложить значения и прибавки по таблице «Стандартный набор по классам»: высокие значения
    /// в главные характеристики класса. Возвращает текст ошибки или null.
    /// </summary>
    public string? Recommend()
    {
        if (Class is not { } cls) return "Сначала выберите класс.";

        if (Method == AbilityMethod.PointBuy)
        {
            Bought = [.. cls.RecommendedScores];
        }
        else
        {
            if (Pool.Any(value => value is null)) return "Сначала введите все шесть бросков.";
            AssignByPriority(cls);
        }
        RecommendBonus(cls);
        return null;
    }

    /// <summary>
    /// Заполнить всё, кроме имени, по рекомендациям: остаётся выбрать класс, предысторию и вид.
    /// Уже сделанные выборы навыков, языков и мастерства сохраняются. Возвращает текст ошибки или null.
    /// </summary>
    public string? FillQuick()
    {
        if (Class is not { } cls || Background is null || Species is not { } species)
            return "Для быстрого создания выберите класс, предысторию и вид.";

        if (species.Lineages.Length > 0 && Lineage is null) LineageId = species.Lineages[0].Id;
        foreach (var language in CreationCatalog.Languages)
        {
            if (Languages.Count >= CreationCatalog.ExtraLanguages) break;
            if (!Languages.Contains(language)) Languages.Add(language);
        }

        Method = AbilityMethod.StandardArray;
        AssignByPriority(cls);
        RecommendBonus(cls);

        if (species.SkillChoice is not null && SpeciesSkill is null)
        {
            SpeciesSkill = SpeciesSkillOptions.FirstOrDefault(skill => !IsGivenBeforeSpecies(skill));
        }
        foreach (var skill in ClassSkillOptions)
        {
            if (ClassSkills.Count >= cls.SkillCount) break;
            if (!ClassSkills.Contains(skill) && !IsGivenBeforeClass(skill)) ClassSkills.Add(skill);
        }

        // Сначала оружие из выбранного набора: мастерство полезно с тем, что уже в руках.
        var carried = (Kit?.Weapons ?? []).Select(w => w.WeaponId);
        foreach (var weaponId in carried.Concat(MasteryOptions.Select(w => w.Id)))
        {
            if (WeaponMasteries.Count >= cls.WeaponMasteryCount) break;
            if (!WeaponMasteries.Contains(weaponId) && cls.CanMaster(CreationCatalog.Weapon(weaponId))) WeaponMasteries.Add(weaponId);
        }

        Alignment ??= "Нейтральный";
        return null;
    }

    // --- Готовый персонаж ---

    /// <summary>
    /// Собрать персонажа из заполненного черновика. Умения класса сюда не входят: их вносит редактор.
    /// </summary>
    public Character Build(DateTime now)
    {
        if (!IsComplete) throw new InvalidOperationException("Черновик заполнен не до конца.");

        var cls = Class!;
        var background = Background!;
        var species = Species!;
        var lineage = Lineage;

        var abilities = new Abilities();
        foreach (var ability in AllAbilities)
        {
            var score = abilities.Get(ability);
            score.Score = Score(ability)!.Value;
            score.IsSaveProficient = cls.SavingThrows.Contains(ability);
        }

        int hitPoints = HitPoints!.Value;
        var kits = new[] { Kit, BackgroundKit }.OfType<StartingKit>().ToList();

        var character = new Character
        {
            Name = Name.Trim(),
            Species = species.Name,
            Lineage = lineage?.Name,
            Background = background.Name,
            CharacterClass = cls.Name,
            Level = Character.MinLevel,
            HitDie = cls.HitDie,
            Speed = Speed!.Value,
            Alignment = Alignment,
            Appearance = TextOrNull(Appearance),
            Biography = TextOrNull(Biography),
            GainsInspirationOnLongRest = species.GainsInspirationOnLongRest,
            HasHeroicInspiration = species.GainsInspirationOnLongRest,
            UpdatedAt = now,
            Abilities = abilities,
            HitPoints = new() { Current = hitPoints, Max = hitPoints },
            ArmorParts = ArmorParts(),
            Weapons = KitWeapons(kits, cls, abilities),
            SkillProficiencies = [.. Skills],
            ToolProficiencies = [.. cls.Tools.Append(background.Tool).Where(tool => !string.IsNullOrWhiteSpace(tool)).Distinct()],
            Languages = [CreationCatalog.CommonLanguage, .. Languages],
            WeaponMasteries = [.. WeaponMasteries.Select(id => CreationCatalog.Weapon(id).Name)],
            Equipment = [.. kits.SelectMany(kit => kit.Items)],
            Gold = Gold,
        };

        if (cls.SpellcastingAbility is AbilityType spellcastingAbility)
        {
            character.Spellcasting = new()
            {
                Ability = spellcastingAbility,
                SlotLevels = [new() { Level = 1, Current = cls.SpellSlots, Max = cls.SpellSlots }],
                RestoresSlotsOnShortRest = cls.RestoresSlotsOnShortRest,
            };
        }

        character.Features.AddRange(species.Traits.Select(trait => trait.ToFeature()));
        if (lineage is not null) character.Features.Add(lineage.Trait.ToFeature());
        character.Features.Add(new()
        {
            Name = $"Черта: {background.Feat}",
            Description = CreationCatalog.FeatDescription(background.Feat),
        });

        foreach (var type in new[] { species.Resistance, lineage?.Resistance }.OfType<DamageType>().Distinct())
        {
            character.Defenses.Add(new() { DamageType = type, Relation = DamageRelation.Resist });
        }

        return character;
    }

    private List<Weapon> KitWeapons(List<StartingKit> kits, ClassOption cls, Abilities abilities)
    {
        // Кинжалы из набора класса и набора предыстории складываются в одну запись.
        var counts = new Dictionary<string, int>();
        var order = new List<string>();
        foreach (var item in kits.SelectMany(kit => kit.Weapons))
        {
            if (!counts.ContainsKey(item.WeaponId)) order.Add(item.WeaponId);
            counts[item.WeaponId] = counts.GetValueOrDefault(item.WeaponId) + item.Count;
        }

        return order
            .Select(CreationCatalog.Weapon)
            .Select(weapon => weapon.ToWeapon(abilities, cls.IsProficientWith(weapon), WeaponMasteries.Contains(weapon.Id), counts[weapon.Id]))
            .ToList();
    }

    /// <summary>
    /// Слагаемые класса брони. Пустой список — у персонажа нет ни доспеха, ни особой защиты,
    /// и Character сам считает 10 + Ловкость.
    /// </summary>
    private List<ArmorPart> ArmorParts()
    {
        var parts = new List<ArmorPart>();
        if (Class is not { } cls) return parts;

        int dexterity = Modifier(AbilityType.Dexterity) ?? 0;
        var kit = Kit;
        bool hasShield = kit?.HasShield == true;

        if (kit?.ArmorId is string armorId)
        {
            var armor = CreationCatalog.Armor(armorId);
            parts.Add(new() { Name = armor.Name, Value = armor.ArmorClass });
            AddModifier(parts, AbilityType.Dexterity, armor.DexterityBonus(dexterity));
        }
        else if (cls.UnarmoredDefense is AbilityType second)
        {
            parts.Add(new() { Name = "Защита без доспехов", Value = 10 });
            AddModifier(parts, AbilityType.Dexterity, dexterity);
            AddModifier(parts, second, Modifier(second) ?? 0);
        }
        else if (hasShield)
        {
            parts.Add(new() { Name = "Без доспехов", Value = 10 });
            AddModifier(parts, AbilityType.Dexterity, dexterity);
        }

        if (hasShield) parts.Add(new() { Name = "Щит", Value = CreationCatalog.ShieldBonus });
        return parts;
    }

    private static void AddModifier(List<ArmorPart> parts, AbilityType ability, int value)
    {
        if (value == 0) return;

        string name = ability switch
        {
            AbilityType.Dexterity => "Ловкость",
            AbilityType.Constitution => "Телосложение",
            AbilityType.Wisdom => "Мудрость",
            _ => ability.ToString(),
        };
        parts.Add(new() { Name = name, Value = value });
    }

    private void AssignByPriority(ClassOption cls)
    {
        var abilities = AllAbilities.OrderByDescending(ability => cls.RecommendedScores[(int)ability]).ToList();
        var slots = Enumerable.Range(0, Pool.Count).OrderByDescending(slot => Pool[slot]).ToList();
        for (int rank = 0; rank < abilities.Count; rank++)
        {
            Assigned[(int)abilities[rank]] = slots[rank];
        }
    }

    private void RecommendBonus(ClassOption cls)
    {
        if (Background is not { } background) return;

        var best = background.Abilities.OrderByDescending(ability => cls.RecommendedScores[(int)ability]).ToList();
        SpreadsBonus = false;
        PlusTwo = best[0];
        PlusOne = best[1];
    }

    private void DropSkillsGivenByBackground()
    {
        ClassSkills.RemoveAll(BackgroundSkills.Contains);
        if (SpeciesSkill is Skill skill && BackgroundSkills.Contains(skill)) SpeciesSkill = null;
    }

    /// <summary>Отметить или снять. Сверх предела не добавляется, но единственный выбор просто заменяется.</summary>
    private static void Toggle<T>(List<T> chosen, T item, int limit)
    {
        if (chosen.Remove(item)) return;

        if (chosen.Count < limit) chosen.Add(item);
        else if (limit == 1) chosen[0] = item;
    }

    private static string? TextOrNull(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
