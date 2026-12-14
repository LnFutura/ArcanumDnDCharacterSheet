using static Arcanum.Domain.ItemCategory;

namespace Arcanum.Domain.Creation;

public static partial class CreationCatalog
{
    // Вещи стартовых наборов с весом из таблиц SRD 5.2.1. Это свойства, а не поля: порядок инициализации
    // статических полей между файлами partial-класса не определён, и списки классов и предысторий
    // могли бы собраться раньше самих вещей.

    private static KitItem ExplorersPack => new("Набор путешественника", Gear, 55);
    private static KitItem DungeoneersPack => new("Набор исследователя подземелий", Gear, 55);
    private static KitItem PriestsPack => new("Набор священника", Gear, 29);
    private static KitItem ScholarsPack => new("Набор учёного", Gear, 22);
    private static KitItem BurglarsPack => new("Набор взломщика", Gear, 42);
    private static KitItem EntertainersPack => new("Набор артиста", Gear, 58.5);

    private static KitItem HolySymbol => new("Священный символ", Trinket, 1);
    private static KitItem DruidicFocus => new("Друидическая фокусировка (веточка омелы)", Trinket);
    private static KitItem ArcaneCrystal => new("Магическая фокусировка (кристалл)", Trinket, 1);
    private static KitItem ArcaneOrb => new("Магическая фокусировка (сфера)", Trinket, 3);

    private static KitItem Arrows => new("Стрелы", Supplies, 0.05, 20, "20 стрел");
    private static KitItem HealersKit => new("Набор лекаря", Supplies, 3);

    private static KitItem Quiver => new("Колчан", Gear, 1);
    private static KitItem Robe => new("Мантия", Gear, 4);
    private static KitItem TravelersClothes => new("Дорожная одежда", Gear, 4);
    private static KitItem Crowbar => new("Ломик", Gear, 5);
    private static KitItem Pouches => new("Кошель", Gear, 1, 2, "2 кошеля");

    // В таблицах SRD 5.2.1 книги заклинаний нет: вес взят из Книги игрока 2014 года.
    private static KitItem Spellbook => new("Книга заклинаний", Papers, 3);
    private static KitItem Book(string topic) => new($"Книга ({topic})", Papers, 5);
    private static KitItem Parchment(int sheets) => new("Пергамент", Papers, 0, sheets, $"Пергамент ({sheets} листов)");

    private static KitItem ThievesTools => new("Воровские инструменты", Tools, 1);
    private static KitItem HerbalismKit => new("Набор травника", Tools, 3);
    private static KitItem CalligraphersSupplies => new("Каллиграфические принадлежности", Tools, 5);

    // Вес зависит от того, что игрок выберет, поэтому не указан.
    private static KitItem MusicalInstrument => new("Музыкальный инструмент на выбор", Tools);
    private static KitItem MonkTool => new("Инструменты ремесленника или музыкальный инструмент на выбор", Tools);
    private static KitItem GamingSet => new("Игровой набор", Tools);
}
