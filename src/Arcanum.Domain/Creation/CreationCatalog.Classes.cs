using static Arcanum.Domain.AbilityType;
using static Arcanum.Domain.Skill;

namespace Arcanum.Domain.Creation;

public static partial class CreationCatalog
{
    private const string ExplorersPack = "Набор путешественника";
    private const string DungeoneersPack = "Набор исследователя подземелий";
    private const string PriestsPack = "Набор священника";
    private const string ScholarsPack = "Набор учёного";
    private const string HolySymbol = "Священный символ";
    private const string Arrows = "20 стрел";
    private const string Quiver = "Колчан";
    private const string ThievesTools = "Воровские инструменты";
    private const string HerbalismKit = "Набор травника";
    private const string MonkTool = "Инструменты ремесленника или музыкальный инструмент на выбор";

    /// <summary>Двенадцать классов SRD 5.2.1: основные черты, стартовое снаряжение и числа 1 уровня.</summary>
    public static IReadOnlyList<ClassOption> Classes { get; } =
    [
        new()
        {
            Id = "barbarian", Name = "Варвар", HitDie = 12,
            PrimaryAbilities = [Strength], SavingThrows = [Strength, Constitution],
            SkillCount = 2, SkillOptions = [AnimalHandling, Athletics, Intimidation, Nature, Perception, Survival],
            RecommendedScores = [15, 13, 14, 10, 12, 8],
            MartialTraining = MartialTraining.All, WeaponMasteryCount = 2, MastersMeleeOnly = true,
            UnarmoredDefense = Constitution,
            Kits =
            [
                new() { Weapons = [new("greataxe"), new("handaxe", 4, "4 ручных топора")], Items = [ExplorersPack], Gold = 15 },
            ],
            GoldInsteadOfKit = 75,
        },
        new()
        {
            Id = "bard", Name = "Бард", HitDie = 8,
            PrimaryAbilities = [Charisma], SavingThrows = [Dexterity, Charisma],
            SkillCount = 3,
            RecommendedScores = [8, 14, 12, 13, 10, 15],
            Tools = ["Три музыкальных инструмента на выбор"],
            Kits =
            [
                new()
                {
                    ArmorId = "leather", Weapons = [new("dagger", 2, "2 кинжала")],
                    Items = ["Музыкальный инструмент на выбор", "Набор артиста"], Gold = 19,
                },
            ],
            GoldInsteadOfKit = 90,
            SpellcastingAbility = Charisma, Cantrips = 2, PreparedSpells = 4, SpellSlots = 2,
        },
        new()
        {
            Id = "cleric", Name = "Жрец", HitDie = 8,
            PrimaryAbilities = [Wisdom], SavingThrows = [Wisdom, Charisma],
            SkillCount = 2, SkillOptions = [History, Insight, Medicine, Persuasion, Religion],
            RecommendedScores = [14, 8, 13, 10, 15, 12],
            Kits =
            [
                new() { ArmorId = "chain-shirt", HasShield = true, Weapons = [new("mace")], Items = [HolySymbol, PriestsPack], Gold = 7 },
            ],
            GoldInsteadOfKit = 110,
            SpellcastingAbility = Wisdom, Cantrips = 3, PreparedSpells = 4, SpellSlots = 2,
        },
        new()
        {
            Id = "druid", Name = "Друид", HitDie = 8,
            PrimaryAbilities = [Wisdom], SavingThrows = [Intelligence, Wisdom],
            SkillCount = 2, SkillOptions = [Arcana, AnimalHandling, Insight, Medicine, Nature, Perception, Religion, Survival],
            RecommendedScores = [8, 12, 14, 13, 15, 10],
            Tools = [HerbalismKit],
            Kits =
            [
                new()
                {
                    ArmorId = "leather", HasShield = true,
                    Weapons = [new("sickle"), new("quarterstaff", Label: "Друидическая фокусировка (боевой посох)")],
                    Items = [ExplorersPack, HerbalismKit], Gold = 9,
                },
            ],
            GoldInsteadOfKit = 50,
            SpellcastingAbility = Wisdom, Cantrips = 2, PreparedSpells = 4, SpellSlots = 2,
        },
        new()
        {
            Id = "fighter", Name = "Воин", HitDie = 10,
            PrimaryAbilities = [Strength, Dexterity], SavingThrows = [Strength, Constitution],
            SkillCount = 2,
            SkillOptions = [Acrobatics, AnimalHandling, Athletics, History, Insight, Intimidation, Persuasion, Perception, Survival],
            RecommendedScores = [15, 14, 13, 8, 10, 12],
            MartialTraining = MartialTraining.All, WeaponMasteryCount = 3,
            Kits =
            [
                new()
                {
                    ArmorId = "chain-mail",
                    Weapons = [new("greatsword"), new("flail"), new("javelin", 8, "8 метательных копий")],
                    Items = [DungeoneersPack], Gold = 4,
                },
                new()
                {
                    ArmorId = "studded-leather",
                    Weapons = [new("scimitar"), new("shortsword"), new("longbow")],
                    Items = [Arrows, Quiver, DungeoneersPack], Gold = 11,
                },
            ],
            GoldInsteadOfKit = 155,
        },
        new()
        {
            Id = "monk", Name = "Монах", HitDie = 8,
            PrimaryAbilities = [Dexterity, Wisdom], SavingThrows = [Strength, Dexterity],
            SkillCount = 2, SkillOptions = [Acrobatics, Athletics, History, Insight, Religion, Stealth],
            RecommendedScores = [12, 15, 13, 10, 14, 8],
            MartialTraining = MartialTraining.Light,
            UnarmoredDefense = Wisdom,
            Tools = [MonkTool],
            Kits =
            [
                new() { Weapons = [new("spear"), new("dagger", 5, "5 кинжалов")], Items = [MonkTool, ExplorersPack], Gold = 11 },
            ],
            GoldInsteadOfKit = 50,
        },
        new()
        {
            Id = "paladin", Name = "Паладин", HitDie = 10,
            PrimaryAbilities = [Strength, Charisma], SavingThrows = [Wisdom, Charisma],
            SkillCount = 2, SkillOptions = [Athletics, Insight, Intimidation, Medicine, Persuasion, Religion],
            RecommendedScores = [15, 10, 13, 8, 12, 14],
            MartialTraining = MartialTraining.All, WeaponMasteryCount = 2,
            Kits =
            [
                new()
                {
                    ArmorId = "chain-mail", HasShield = true,
                    Weapons = [new("longsword"), new("javelin", 6, "6 метательных копий")],
                    Items = [HolySymbol, PriestsPack], Gold = 9,
                },
            ],
            GoldInsteadOfKit = 150,
            SpellcastingAbility = Charisma, PreparedSpells = 2, SpellSlots = 2,
        },
        new()
        {
            Id = "ranger", Name = "Следопыт", HitDie = 10,
            PrimaryAbilities = [Dexterity, Wisdom], SavingThrows = [Strength, Dexterity],
            SkillCount = 3, SkillOptions = [AnimalHandling, Athletics, Insight, Investigation, Nature, Perception, Stealth, Survival],
            RecommendedScores = [12, 15, 13, 8, 14, 10],
            MartialTraining = MartialTraining.All, WeaponMasteryCount = 2,
            Kits =
            [
                new()
                {
                    ArmorId = "studded-leather",
                    Weapons = [new("scimitar"), new("shortsword"), new("longbow")],
                    Items = [Arrows, Quiver, "Друидическая фокусировка (веточка омелы)", ExplorersPack], Gold = 7,
                },
            ],
            GoldInsteadOfKit = 150,
            SpellcastingAbility = Wisdom, PreparedSpells = 2, SpellSlots = 2,
        },
        new()
        {
            Id = "rogue", Name = "Плут", HitDie = 8,
            PrimaryAbilities = [Dexterity], SavingThrows = [Dexterity, Intelligence],
            SkillCount = 4,
            SkillOptions = [Acrobatics, Athletics, Deception, Insight, Intimidation, Investigation, Perception, Persuasion, SleightOfHand, Stealth],
            RecommendedScores = [12, 15, 13, 14, 10, 8],
            MartialTraining = MartialTraining.FinesseOrLight, WeaponMasteryCount = 2,
            Tools = [ThievesTools],
            Kits =
            [
                new()
                {
                    ArmorId = "leather",
                    Weapons = [new("dagger", 2, "2 кинжала"), new("shortsword"), new("shortbow")],
                    Items = [Arrows, Quiver, ThievesTools, "Набор взломщика"], Gold = 8,
                },
            ],
            GoldInsteadOfKit = 100,
        },
        new()
        {
            Id = "sorcerer", Name = "Чародей", HitDie = 6,
            PrimaryAbilities = [Charisma], SavingThrows = [Constitution, Charisma],
            SkillCount = 2, SkillOptions = [Arcana, Deception, Insight, Intimidation, Persuasion, Religion],
            RecommendedScores = [10, 13, 14, 8, 12, 15],
            Kits =
            [
                new()
                {
                    Weapons = [new("spear"), new("dagger", 2, "2 кинжала")],
                    Items = ["Магическая фокусировка (кристалл)", DungeoneersPack], Gold = 28,
                },
            ],
            GoldInsteadOfKit = 50,
            SpellcastingAbility = Charisma, Cantrips = 4, PreparedSpells = 2, SpellSlots = 2,
        },
        new()
        {
            Id = "warlock", Name = "Колдун", HitDie = 8,
            PrimaryAbilities = [Charisma], SavingThrows = [Wisdom, Charisma],
            SkillCount = 2, SkillOptions = [Arcana, Deception, History, Intimidation, Investigation, Nature, Religion],
            RecommendedScores = [8, 14, 13, 12, 10, 15],
            Kits =
            [
                new()
                {
                    ArmorId = "leather",
                    Weapons = [new("sickle"), new("dagger", 2, "2 кинжала")],
                    Items = ["Магическая фокусировка (сфера)", "Книга (оккультные знания)", ScholarsPack], Gold = 15,
                },
            ],
            GoldInsteadOfKit = 100,
            SpellcastingAbility = Charisma, Cantrips = 2, PreparedSpells = 2, SpellSlots = 1, RestoresSlotsOnShortRest = true,
        },
        new()
        {
            Id = "wizard", Name = "Волшебник", HitDie = 6,
            PrimaryAbilities = [Intelligence], SavingThrows = [Intelligence, Wisdom],
            SkillCount = 2, SkillOptions = [Arcana, History, Insight, Investigation, Medicine, Nature, Religion],
            RecommendedScores = [8, 12, 13, 15, 14, 10],
            Kits =
            [
                new()
                {
                    Weapons = [new("dagger", 2, "2 кинжала"), new("quarterstaff", Label: "Магическая фокусировка (боевой посох)")],
                    Items = ["Мантия", "Книга заклинаний", ScholarsPack], Gold = 5,
                },
            ],
            GoldInsteadOfKit = 55,
            SpellcastingAbility = Intelligence, Cantrips = 3, PreparedSpells = 4, SpellSlots = 2,
        },
    ];
}
