namespace Arcanum.Domain;

/// <summary>
/// Тексты персонажа: описание (кампания, мировоззрение, внешность, биография) и журнал заметок.
/// </summary>
public partial class Character
{
    public const int MaxCampaignLength = 80;
    public const int MaxAlignmentLength = 40;
    public const int MaxAppearanceLength = 2000;
    public const int MaxBiographyLength = 20_000;

    public const int MaxJournalEntries = 300;
    public const int MaxJournalTitleLength = 100;
    public const int MaxJournalTextLength = 20_000;

    /// <summary>Записи журнала в порядке создания. В каком порядке их показывать, решает JournalEntries.</summary>
    public List<JournalEntry> Journal { get; set; } = [];

    // --- Описание ---

    /// <summary>
    /// Задать описание целиком: форма правки отдаёт все четыре поля сразу. Пустой текст означает «не указано».
    /// Мировоззрение — свободный текст: кроме девяти привычных бывает и «без мировоззрения».
    /// Возвращает текст ошибки или null.
    /// </summary>
    public string? SetProfile(string? campaign, string? alignment, string? appearance, string? biography)
    {
        campaign = TextOrNull(campaign);
        alignment = TextOrNull(alignment);
        appearance = TextOrNull(appearance);
        biography = TextOrNull(biography);

        if (ProfileProblem(campaign, alignment, appearance, biography) is { } problem) return problem;

        Campaign = campaign;
        Alignment = alignment;
        Appearance = appearance;
        Biography = biography;
        return null;
    }

    private static string? ProfileProblem(string? campaign, string? alignment, string? appearance, string? biography) =>
        campaign?.Length > MaxCampaignLength ? $"Название кампании длиннее {MaxCampaignLength} знаков."
        : alignment?.Length > MaxAlignmentLength ? $"Мировоззрение длиннее {MaxAlignmentLength} знаков."
        : appearance?.Length > MaxAppearanceLength ? $"Описание внешности длиннее {MaxAppearanceLength} знаков."
        : biography?.Length > MaxBiographyLength ? $"Биография длиннее {MaxBiographyLength} знаков."
        : null;

    private static string? TextOrNull(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    // --- Журнал ---

    /// <summary>
    /// Записи для показа: закреплённые первыми, внутри каждой группы новые сверху.
    /// Метка и строка поиска сужают список; без них возвращаются все записи.
    /// </summary>
    public List<JournalEntry> JournalEntries(JournalCategory? category = null, string? search = null) =>
        Journal
            .Where(entry => entry.Matches(category, search))
            .OrderByDescending(entry => entry.IsPinned)
            .ThenByDescending(entry => entry.CreatedAt)
            .ToList();

    public JournalEntry? FindJournalEntry(Guid id) => Journal.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Добавить запись или изменить существующую с тем же номером: форма правки отдаёт заголовок, текст и метку.
    /// Время создания и закрепление берутся из прежней записи, а не из присланной.
    /// Возвращает текст ошибки или null.
    /// </summary>
    public string? SaveJournalEntry(JournalEntry entry, DateTime now)
    {
        string title = entry.Title.Trim();
        string text = entry.Text.Trim();
        if (JournalEntryProblem(title, text) is { } problem) return problem;

        var existing = FindJournalEntry(entry.Id);
        if (existing is null)
        {
            if (Journal.Count >= MaxJournalEntries) return TooManyJournalEntries;

            Journal.Add(new JournalEntry
            {
                Id = entry.Id, Title = title, Text = text, Category = entry.Category, CreatedAt = now, UpdatedAt = now,
            });
            return null;
        }

        // Правка без изменений не должна помечать запись изменённой.
        if (existing.Title == title && existing.Text == text && existing.Category == entry.Category) return null;

        existing.Title = title;
        existing.Text = text;
        existing.Category = entry.Category;
        existing.UpdatedAt = now;
        return null;
    }

    // Заголовок необязателен: быстрая заметка в одну строку тоже запись. Пустой не может быть только вся запись.
    private static string? JournalEntryProblem(string title, string text) =>
        title.Length == 0 && text.Length == 0 ? "В записи должен быть заголовок или текст."
        : title.Length > MaxJournalTitleLength ? $"Заголовок записи длиннее {MaxJournalTitleLength} знаков."
        : text.Length > MaxJournalTextLength ? $"Текст записи длиннее {MaxJournalTextLength} знаков."
        : null;

    public string? SetJournalPinned(Guid id, bool isPinned)
    {
        if (FindJournalEntry(id) is not { } entry) return NoSuchJournalEntry;

        entry.IsPinned = isPinned;
        return null;
    }

    /// <summary>Убрать запись. Возвращает её, чтобы удаление можно было отменить; null — такой записи не было.</summary>
    public JournalEntry? RemoveJournalEntry(Guid id)
    {
        var entry = FindJournalEntry(id);
        if (entry is not null) Journal.Remove(entry);
        return entry;
    }

    /// <summary>Вернуть только что удалённую запись такой, какой она была: с прежними временем и закреплением.</summary>
    public string? RestoreJournalEntry(JournalEntry entry)
    {
        if (FindJournalEntry(entry.Id) is not null) return null;
        if (Journal.Count >= MaxJournalEntries) return TooManyJournalEntries;
        if (JournalEntryProblem(entry.Title.Trim(), entry.Text.Trim()) is { } problem) return problem;

        Journal.Add(entry);
        return null;
    }

    private void ValidateNotes(List<string> errors)
    {
        if (ProfileProblem(Campaign, Alignment, Appearance, Biography) is { } profileProblem) errors.Add(profileProblem);

        if (Journal.Count > MaxJournalEntries) errors.Add(TooManyJournalEntries);
        if (Journal.Select(entry => entry.Id).Distinct().Count() != Journal.Count) errors.Add("Запись журнала не может повторяться.");
        foreach (var problem in Journal.Select(entry => JournalEntryProblem(entry.Title.Trim(), entry.Text.Trim())).OfType<string>().Distinct())
        {
            errors.Add(problem);
        }
    }

    private const string NoSuchJournalEntry = "Такой записи нет.";
    private static readonly string TooManyJournalEntries = $"В журнале может быть не больше {MaxJournalEntries} записей.";
}
