using Arcanum.Domain;
using Arcanum.Domain.Creation;

namespace Arcanum.Client.Components;

/// <summary>Подписи экрана «Заметки»: метки записей, даты и счётчики.</summary>
public static class NotesTexts
{
    /// <summary>Метки в порядке макета: так идут и отборы над журналом, и выбор в правке записи.</summary>
    public static readonly JournalCategory[] Categories =
        [JournalCategory.Quest, JournalCategory.Person, JournalCategory.Place, JournalCategory.Other];

    // Текст длиннее показывается в журнале и в карточке персонажа первыми тремя строками.
    private const int LongTextLength = 180;
    private const int LongTextLines = 4;

    private static readonly TimeSpan EditGap = TimeSpan.FromMinutes(1);

    private static readonly string[] MonthsGenitive =
    [
        "января", "февраля", "марта", "апреля", "мая", "июня",
        "июля", "августа", "сентября", "октября", "ноября", "декабря",
    ];

    /// <summary>Метка на записи: в единственном числе.</summary>
    public static string Tag(JournalCategory category) => category switch
    {
        JournalCategory.Quest => "Задание",
        JournalCategory.Person => "Персонаж",
        JournalCategory.Place => "Место",
        JournalCategory.Other => "Разное",
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, null),
    };

    /// <summary>Название отбора над журналом: во множественном числе.</summary>
    public static string Filter(JournalCategory category) => category switch
    {
        JournalCategory.Quest => "Задания",
        JournalCategory.Person => "Персонажи",
        JournalCategory.Place => "Места",
        JournalCategory.Other => "Разное",
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, null),
    };

    public static string TagClass(JournalCategory category) => category switch
    {
        JournalCategory.Quest => "q",
        JournalCategory.Person => "p",
        JournalCategory.Place => "m",
        JournalCategory.Other => "o",
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, null),
    };

    public static string Count(int count) => $"{count} {Format.Plural(count, "запись", "записи", "записей")}";

    /// <summary>Не помещается ли текст в три строки карточки. Точно это знает только браузер, здесь оценка по длине.</summary>
    public static bool IsLong(string? text) =>
        text is not null && (text.Length > LongTextLength || text.Count(letter => letter == '\n') >= LongTextLines - 1);

    /// <summary>День записи: «12 декабря», а для прошлых лет с годом. Время местное.</summary>
    public static string Date(DateTime day, DateTime now)
    {
        string text = $"{day.Day} {MonthsGenitive[day.Month - 1]}";
        return day.Year == now.Year ? text : $"{text} {day.Year}";
    }

    /// <summary>Приписка о правке в режиме чтения; null — запись не меняли. Время местное.</summary>
    public static string? Edited(DateTime created, DateTime updated, DateTime now)
    {
        if (updated - created < EditGap) return null;

        int days = (now.Date - updated.Date).Days;
        return days switch
        {
            <= 0 => "изменено сегодня",
            1 => "изменено вчера",
            _ => $"изменено {Date(updated, now)}",
        };
    }

    /// <summary>Какая из девяти клеток сетки мировоззрений закрашена; null — мировоззрение не выбрано или своё.</summary>
    public static int? AlignmentCell(string? alignment)
    {
        for (int cell = 0; cell < CreationCatalog.Alignments.Count; cell++)
        {
            if (CreationCatalog.Alignments[cell] == alignment) return cell;
        }
        return null;
    }

    /// <summary>Сообщение об удалённой записи: по заголовку, а у записи без заголовка без него.</summary>
    public static string Removed(JournalEntry entry) =>
        entry.Title.Length == 0 ? "Запись удалена" : $"Запись «{entry.Title}» удалена";
}
