namespace Arcanum.Domain;

/// <summary>Метка записи журнала: по ней экран «Заметки» отбирает записи.</summary>
public enum JournalCategory
{
    Quest,
    Person,
    Place,
    Other,
}

/// <summary>Запись журнала персонажа: заметка игрока о задании, встреченном персонаже, месте или сессии.</summary>
public class JournalEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";

    /// <summary>null — запись без метки: она видна только в общем списке.</summary>
    public JournalCategory? Category { get; set; }

    public bool IsPinned { get; set; }

    // Оба времени в UTC. Дата записи на экране — день создания, правка её не сдвигает.
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Подходит ли запись под метку и строку поиска. Пустая метка и пустой поиск подходят любой записи.</summary>
    public bool Matches(JournalCategory? category, string? search)
    {
        if (category is not null && Category != category) return false;
        if (string.IsNullOrWhiteSpace(search)) return true;

        string needle = search.Trim();
        return Title.Contains(needle, StringComparison.OrdinalIgnoreCase)
            || Text.Contains(needle, StringComparison.OrdinalIgnoreCase);
    }
}
