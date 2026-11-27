namespace Arcanum.Domain.Creation;

/// <summary>
/// Справочник для создания персонажа 1 уровня: классы, виды, предыстории, оружие и доспехи из SRD 5.2.1.
/// Лежит в домене кодом, а не в базе: данные не меняются, а нужны и телефону без сети.
/// Сюда попадает только свободное содержимое SRD; остальное игрок вводит сам, например свою предысторию.
/// </summary>
public static partial class CreationCatalog
{
    public const string CommonLanguage = "Общий";

    /// <summary>Сколько языков персонаж выбирает сверх Общего.</summary>
    public const int ExtraLanguages = 2;

    public const int PointBudget = 27;
    public const int MinBoughtScore = 8;
    public const int MaxBoughtScore = 15;
    public const int MinRolledScore = 3;
    public const int MaxRolledScore = 18;

    /// <summary>Выше этого значения прибавки предыстории характеристику не поднимают.</summary>
    public const int MaxStartingScore = 20;

    public static IReadOnlyList<int> StandardArray { get; } = [15, 14, 13, 12, 10, 8];

    /// <summary>Стандартные языки. Редкие в список не входят: их даёт мастер игры.</summary>
    public static IReadOnlyList<string> Languages { get; } =
    [
        "Общий язык жестов", "Драконий", "Дварфийский", "Эльфийский", "Великаний",
        "Гномий", "Гоблинский", "Полуросликов", "Орочий",
    ];

    public static IReadOnlyList<string> Alignments { get; } =
    [
        "Законно-добрый", "Нейтрально-добрый", "Хаотично-добрый",
        "Законно-нейтральный", "Нейтральный", "Хаотично-нейтральный",
        "Законно-злой", "Нейтрально-злой", "Хаотично-злой",
    ];

    /// <summary>Цена значения при покупке за очки: до 13 по очку за шаг, 14 и 15 по два.</summary>
    public static int PointCost(int score) => score switch
    {
        <= MinBoughtScore => 0,
        <= 13 => score - MinBoughtScore,
        14 => 7,
        _ => 9,
    };

    public static ClassOption? FindClass(string? id) => Classes.FirstOrDefault(c => c.Id == id);

    public static SpeciesOption? FindSpecies(string? id) => Species.FirstOrDefault(s => s.Id == id);

    public static BackgroundOption? FindBackground(string? id) => Backgrounds.FirstOrDefault(b => b.Id == id);

    public static WeaponOption? FindWeapon(string? id) => Weapons.FirstOrDefault(w => w.Id == id);

    public static WeaponOption Weapon(string id) =>
        FindWeapon(id) ?? throw new ArgumentException($"В справочнике нет оружия «{id}».", nameof(id));

    public static ArmorOption Armor(string id) =>
        Armors.FirstOrDefault(a => a.Id == id) ?? throw new ArgumentException($"В справочнике нет доспеха «{id}».", nameof(id));

    /// <summary>Текст черты по названию. У «Посвящённого в магию (жрец)» текст общий с другими списками.</summary>
    public static string FeatDescription(string feat) =>
        OriginFeats.FirstOrDefault(f => feat.StartsWith(f.Name, StringComparison.OrdinalIgnoreCase))?.Description ?? "";
}
