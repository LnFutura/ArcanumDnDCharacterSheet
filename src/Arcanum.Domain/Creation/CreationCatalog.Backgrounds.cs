using static Arcanum.Domain.AbilityType;
using static Arcanum.Domain.Skill;

namespace Arcanum.Domain.Creation;

public static partial class CreationCatalog
{
    private const string CalligraphersSupplies = "Каллиграфические принадлежности";
    private const string TravelersClothes = "Дорожная одежда";

    /// <summary>Черты происхождения SRD 5.2.1.</summary>
    public static IReadOnlyList<TraitOption> OriginFeats { get; } =
    [
        new("Бдительный",
            "К броску инициативы добавляется бонус мастерства. Сразу после броска можно обменяться инициативой " +
            "с согласным союзником, если ни один из вас не недееспособен."),
        new("Посвящённый в магию",
            "Два заговора и одно заклинание 1 уровня из списка жреца, друида или волшебника. Заклинание всегда " +
            "подготовлено, раз за долгий отдых накладывается без ячейки, а также ячейками. Заклинательная " +
            "характеристика — Интеллект, Мудрость или Харизма на выбор."),
        new("Свирепый атакующий",
            "Раз за ход при попадании оружием можно бросить кости урона оружия дважды и выбрать любой из результатов."),
        new("Умелый",
            "Владение тремя навыками или инструментами на выбор в любом сочетании."),
    ];

    /// <summary>Четыре предыстории SRD 5.2.1. Остальные игрок заводит как свою.</summary>
    public static IReadOnlyList<BackgroundOption> Backgrounds { get; } =
    [
        new()
        {
            Id = "acolyte", Name = "Аколит",
            Abilities = [Intelligence, Wisdom, Charisma],
            Feat = "Посвящённый в магию (жрец)",
            Skills = [Insight, Religion],
            Tool = CalligraphersSupplies,
            Kit = new() { Items = [CalligraphersSupplies, "Книга (молитвы)", HolySymbol, "Пергамент (10 листов)", "Мантия"], Gold = 8 },
        },
        new()
        {
            Id = "criminal", Name = "Преступник",
            Abilities = [Dexterity, Constitution, Intelligence],
            Feat = "Бдительный",
            Skills = [SleightOfHand, Stealth],
            Tool = ThievesTools,
            Kit = new()
            {
                Weapons = [new("dagger", 2, "2 кинжала")],
                Items = [ThievesTools, "Ломик", "2 кошеля", TravelersClothes], Gold = 16,
            },
        },
        new()
        {
            Id = "sage", Name = "Мудрец",
            Abilities = [Constitution, Intelligence, Wisdom],
            Feat = "Посвящённый в магию (волшебник)",
            Skills = [Arcana, History],
            Tool = CalligraphersSupplies,
            Kit = new()
            {
                Weapons = [new("quarterstaff")],
                Items = [CalligraphersSupplies, "Книга (история)", "Пергамент (8 листов)", "Мантия"], Gold = 8,
            },
        },
        new()
        {
            Id = "soldier", Name = "Солдат",
            Abilities = [Strength, Dexterity, Constitution],
            Feat = "Свирепый атакующий",
            Skills = [Athletics, Intimidation],
            Tool = "Игровой набор на выбор",
            Kit = new()
            {
                Weapons = [new("spear"), new("shortbow")],
                Items = [Arrows, "Игровой набор", "Набор лекаря", Quiver, TravelersClothes], Gold = 14,
            },
        },
    ];
}
