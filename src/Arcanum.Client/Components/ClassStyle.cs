namespace Arcanum.Client.Components;

/// <summary>Цвет и эмблема класса на экране выбора. Hue — оттенок цвета в oklch.</summary>
public sealed record ClassStyle(int Hue, string Glyph)
{
    private static readonly ClassStyle Default = new(82, "✦");

    // Класс у персонажа это свободный текст, поэтому незнакомый получает нейтральный вид.
    private static readonly Dictionary<string, ClassStyle> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Бард"] = new(340, "♪"),
        ["Варвар"] = new(28, "⚒︎"),
        ["Воин"] = new(45, "⚔︎"),
        ["Волшебник"] = new(250, "✺"),
        ["Друид"] = new(130, "❦"),
        ["Жрец"] = new(95, "☩"),
        ["Колдун"] = new(305, "☾"),
        ["Монах"] = new(200, "☯︎"),
        ["Паладин"] = new(80, "✠"),
        ["Плут"] = new(150, "✧"),
        ["Следопыт"] = new(165, "➶"),
        ["Чародей"] = new(0, "✹"),
    };

    public static ClassStyle For(string characterClass) => Known.GetValueOrDefault(characterClass.Trim()) ?? Default;
}
