using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Arcanum.Domain;

/// <summary>Карточка заклинания: запись справочника SRD или своё заклинание игрока.</summary>
public class Spell
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public int Level { get; set; }
    public string School { get; set; } = "";
    public string CastingTime { get; set; } = "";
    public string Range { get; set; } = "";
    public string Components { get; set; } = "";
    public string Duration { get; set; } = "";
    public bool RequiresConcentration { get; set; }
    public bool IsRitual { get; set; }
    public string Description { get; set; } = "";
    public SpellSource Source { get; set; } = SpellSource.Custom;

    // Прибавки на время действия заклинания: из текста справочника их не извлечь, поэтому они заданы данными.
    public int ArmorClassBonus { get; set; }
    public string? AttackDie { get; set; }
    public string? SaveDie { get; set; }

    public bool IsCantrip => Level == 0;

    public bool HasBonus => ArmorClassBonus != 0 || AttackDie is not null || SaveDie is not null;

    /// <summary>Что тратится на наложение; null — накладывается дольше хода и в бою не применяется.</summary>
    public ActionKind? CastingAction =>
        CastingTime.StartsWith("Bonus Action", StringComparison.OrdinalIgnoreCase) ? ActionKind.BonusAction
        : CastingTime.StartsWith("Reaction", StringComparison.OrdinalIgnoreCase) ? ActionKind.Reaction
        : CastingTime.StartsWith("Action", StringComparison.OrdinalIgnoreCase) ? ActionKind.Action
        : null;

    /// <summary>Длительность из текста справочника; null — неопределённая, например «Until dispelled».</summary>
    public int? DurationMinutes
    {
        get
        {
            if (Duration.StartsWith("Instantaneous", StringComparison.OrdinalIgnoreCase)) return 0;

            var match = DurationPattern.Match(Duration);
            if (!match.Success) return null;

            int count = int.Parse(match.Groups[1].Value);
            return match.Groups[2].Value.ToLowerInvariant() switch
            {
                "round" => count / RoundsPerMinute,
                "minute" => count,
                "hour" => count * 60,
                "day" => count * 60 * 24,
                _ => null,
            };
        }
    }

    private const int RoundsPerMinute = 10;

    private static readonly Regex DurationPattern = new(@"(\d+)\s*(round|minute|hour|day)", RegexOptions.IgnoreCase);

    public List<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(Name)) errors.Add("У заклинания должно быть название.");
        if (Level is < 0 or > 9) errors.Add("Уровень заклинания должен быть от 0 до 9.");
        return errors;
    }

    /// <summary>
    /// Постоянный идентификатор заклинания SRD по его ключу из справочника, например "bless".
    /// Один и тот же ключ всегда даёт один и тот же Guid, поэтому телефон, сервер и демо-персонаж
    /// ссылаются на заклинание одинаково, даже если справочник загружен в разные базы.
    /// </summary>
    public static Guid SrdId(string index)
    {
        var hash = SHA1.HashData(Encoding.UTF8.GetBytes("arcanum:srd:" + index));
        var bytes = hash[..16];
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x50); // версия 5: Guid получен из имени
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80); // стандартный вариант Guid
        return new Guid(bytes, bigEndian: true);
    }
}
