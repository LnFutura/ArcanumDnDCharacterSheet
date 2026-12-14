using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class JournalTests
{
    private static readonly DateTime Monday = new(2026, 12, 7, 18, 0, 0, DateTimeKind.Utc);

    private static JournalEntry Entry(string title, string text = "", JournalCategory? category = null) =>
        new() { Title = title, Text = text, Category = category };

    private static Character HeroWithJournal()
    {
        var hero = TestCharacters.Paladin();
        Assert.Null(hero.SaveJournalEntry(Entry("Вальгрен", "Деревня в долине.", JournalCategory.Place), Monday));
        Assert.Null(hero.SaveJournalEntry(Entry("Мадам Вельна", "Гадалка у моста.", JournalCategory.Person), Monday.AddHours(1)));
        Assert.Null(hero.SaveJournalEntry(Entry("Сессия 12: итоги", "Добрались до Вальгрена к ночи."), Monday.AddDays(7)));
        Assert.Null(hero.SaveJournalEntry(Entry("Вернуть серебряный символ", "Награда — 50 зм.", JournalCategory.Quest), Monday.AddDays(7).AddHours(1)));
        return hero;
    }

    private static string[] Titles(IEnumerable<JournalEntry> entries) => [.. entries.Select(entry => entry.Title)];

    // --- Добавление и правка ---

    [Fact]
    public void NewEntry_GetsBothTimesAndTrimmedText()
    {
        var hero = TestCharacters.Paladin();
        var draft = Entry("  Вальгрен  ", "  Туман не уходит.\n", JournalCategory.Place);
        draft.IsPinned = true;
        draft.CreatedAt = Monday.AddYears(-5);

        Assert.Null(hero.SaveJournalEntry(draft, Monday));

        var saved = Assert.Single(hero.Journal);
        Assert.Equal((draft.Id, "Вальгрен", "Туман не уходит.", JournalCategory.Place), (saved.Id, saved.Title, saved.Text, saved.Category));
        Assert.Equal((Monday, Monday), (saved.CreatedAt, saved.UpdatedAt));
        // Закрепление и время приходят не из формы: закрепляют отдельным действием.
        Assert.False(saved.IsPinned);
    }

    [Fact]
    public void Edit_KeepsCreationTimeAndPin_AndMarksUpdate()
    {
        var hero = HeroWithJournal();
        var place = hero.Journal[0];
        hero.SetJournalPinned(place.Id, true);

        var edited = new JournalEntry { Id = place.Id, Title = "Вальгрен", Text = "Таверна «Синий фонарь».", Category = JournalCategory.Place };
        Assert.Null(hero.SaveJournalEntry(edited, Monday.AddDays(3)));

        Assert.Equal(4, hero.Journal.Count);
        Assert.Equal("Таверна «Синий фонарь».", place.Text);
        Assert.Equal((Monday, Monday.AddDays(3)), (place.CreatedAt, place.UpdatedAt));
        Assert.True(place.IsPinned);
    }

    [Fact]
    public void Edit_WithoutChanges_DoesNotMarkUpdate()
    {
        var hero = HeroWithJournal();
        var place = hero.Journal[0];

        var same = new JournalEntry { Id = place.Id, Title = " Вальгрен ", Text = "Деревня в долине.", Category = JournalCategory.Place };
        Assert.Null(hero.SaveJournalEntry(same, Monday.AddDays(3)));

        Assert.Equal(Monday, place.UpdatedAt);
    }

    [Fact]
    public void Entry_NeedsTitleOrText()
    {
        var hero = TestCharacters.Paladin();

        Assert.NotNull(hero.SaveJournalEntry(Entry("  ", " \n "), Monday));
        Assert.Empty(hero.Journal);

        Assert.Null(hero.SaveJournalEntry(Entry("", "Арно должен нам 10 зм."), Monday));
        Assert.Null(hero.SaveJournalEntry(Entry("Мост"), Monday));
        Assert.Equal(2, hero.Journal.Count);
    }

    [Fact]
    public void Entry_RejectsTooLongTitleAndText()
    {
        var hero = TestCharacters.Paladin();

        Assert.NotNull(hero.SaveJournalEntry(Entry(new string('а', Character.MaxJournalTitleLength + 1)), Monday));
        Assert.NotNull(hero.SaveJournalEntry(Entry("Длинная", new string('а', Character.MaxJournalTextLength + 1)), Monday));
        Assert.Null(hero.SaveJournalEntry(Entry(new string('а', Character.MaxJournalTitleLength), new string('а', Character.MaxJournalTextLength)), Monday));
        Assert.Single(hero.Journal);
    }

    [Fact]
    public void Journal_HasLimit_ButExistingEntriesStayEditable()
    {
        var hero = TestCharacters.Paladin();
        for (int i = 0; i < Character.MaxJournalEntries; i++)
        {
            Assert.Null(hero.SaveJournalEntry(Entry($"Запись {i}"), Monday));
        }

        Assert.NotNull(hero.SaveJournalEntry(Entry("Лишняя"), Monday));

        var first = hero.Journal[0];
        Assert.Null(hero.SaveJournalEntry(new JournalEntry { Id = first.Id, Title = "Переименована" }, Monday));
        Assert.Equal(Character.MaxJournalEntries, hero.Journal.Count);
        Assert.Empty(hero.Validate());
    }

    // --- Порядок, метки и поиск ---

    [Fact]
    public void Entries_GoNewestFirst_PinnedOnTop()
    {
        var hero = HeroWithJournal();
        Assert.Equal(["Вернуть серебряный символ", "Сессия 12: итоги", "Мадам Вельна", "Вальгрен"], Titles(hero.JournalEntries()));

        Assert.Null(hero.SetJournalPinned(hero.Journal[0].Id, true));
        Assert.Equal(["Вальгрен", "Вернуть серебряный символ", "Сессия 12: итоги", "Мадам Вельна"], Titles(hero.JournalEntries()));

        Assert.Null(hero.SetJournalPinned(hero.Journal[0].Id, false));
        Assert.Equal("Вернуть серебряный символ", hero.JournalEntries()[0].Title);
    }

    [Fact]
    public void Entries_FilterByCategory_UntaggedOnlyInFullList()
    {
        var hero = HeroWithJournal();

        Assert.Equal(["Вальгрен"], Titles(hero.JournalEntries(JournalCategory.Place)));
        Assert.Equal(["Вернуть серебряный символ"], Titles(hero.JournalEntries(JournalCategory.Quest)));
        Assert.Empty(hero.JournalEntries(JournalCategory.Other));
        Assert.Contains("Сессия 12: итоги", Titles(hero.JournalEntries()));
    }

    [Theory]
    [InlineData("вельна", "Мадам Вельна")]          // заголовок, регистр не важен
    [InlineData("  ГАДАЛКА ", "Мадам Вельна")]      // текст, пробелы по краям не мешают
    [InlineData("вальгрен", "Сессия 12: итоги|Вальгрен")]
    [InlineData("дракон", "")]
    public void Entries_SearchInTitleAndText(string search, string expected)
    {
        var hero = HeroWithJournal();

        Assert.Equal(expected, string.Join("|", Titles(hero.JournalEntries(search: search))));
    }

    [Fact]
    public void Search_NarrowsWithinCategory()
    {
        var hero = HeroWithJournal();

        Assert.Equal(["Вальгрен"], Titles(hero.JournalEntries(JournalCategory.Place, "вальгрен")));
        Assert.Empty(hero.JournalEntries(JournalCategory.Person, "вальгрен"));
    }

    // --- Удаление с отменой ---

    [Fact]
    public void RemovedEntry_ComesBackUnchanged()
    {
        var hero = HeroWithJournal();
        var quest = hero.Journal[3];
        hero.SetJournalPinned(quest.Id, true);

        var removed = hero.RemoveJournalEntry(quest.Id);
        Assert.Same(quest, removed);
        Assert.Equal(3, hero.Journal.Count);
        Assert.Null(hero.RemoveJournalEntry(quest.Id));

        Assert.Null(hero.RestoreJournalEntry(removed!));
        // Вернуть дважды нельзя: запись в журнале одна.
        Assert.Null(hero.RestoreJournalEntry(removed!));

        Assert.Equal(4, hero.Journal.Count);
        Assert.Equal("Вернуть серебряный символ", hero.JournalEntries()[0].Title);
        Assert.True(hero.FindJournalEntry(quest.Id)!.IsPinned);
        Assert.Equal(Monday.AddDays(7).AddHours(1), quest.CreatedAt);
    }

    [Fact]
    public void UnknownEntry_CannotBePinned()
    {
        Assert.NotNull(HeroWithJournal().SetJournalPinned(Guid.NewGuid(), true));
    }

    // --- Описание персонажа ---

    [Fact]
    public void Profile_TrimsText_AndBlankMeansNotSet()
    {
        var hero = TestCharacters.Paladin();

        Assert.Null(hero.SetProfile("  Тени Барового ", "Законно-добрый", " Высокий.\n", "Младший сын.\n\nУшёл в храм."));
        Assert.Equal(("Тени Барового", "Законно-добрый", "Высокий.", "Младший сын.\n\nУшёл в храм."),
            (hero.Campaign, hero.Alignment, hero.Appearance, hero.Biography));

        Assert.Null(hero.SetProfile(" ", null, "", "\n"));
        Assert.Equal((null, null, null, null), (hero.Campaign, hero.Alignment, hero.Appearance, hero.Biography));
    }

    [Fact]
    public void Profile_RejectsTooLongText_AndKeepsPrevious()
    {
        var hero = TestCharacters.Paladin();
        hero.SetProfile("Тени Барового", null, "Высокий.", null);

        Assert.NotNull(hero.SetProfile(new string('а', Character.MaxCampaignLength + 1), null, null, null));
        Assert.NotNull(hero.SetProfile(null, new string('а', Character.MaxAlignmentLength + 1), null, null));
        Assert.NotNull(hero.SetProfile(null, null, new string('а', Character.MaxAppearanceLength + 1), null));
        Assert.NotNull(hero.SetProfile(null, null, null, new string('а', Character.MaxBiographyLength + 1)));

        Assert.Equal(("Тени Барового", "Высокий."), (hero.Campaign, hero.Appearance));
    }

    // --- Проверка присланного персонажа ---

    [Fact]
    public void Validate_ChecksJournalAndProfile()
    {
        var hero = HeroWithJournal();
        Assert.Empty(hero.Validate());

        hero.Journal.Add(new JournalEntry { Title = " ", Text = "" });
        hero.Journal.Add(new JournalEntry { Id = hero.Journal[0].Id, Title = "Повтор" });
        hero.Biography = new string('а', Character.MaxBiographyLength + 1);

        var errors = hero.Validate();
        Assert.Contains(errors, error => error.Contains("заголовок или текст"));
        Assert.Contains(errors, error => error.Contains("повторяться"));
        Assert.Contains(errors, error => error.Contains("Биография"));
    }

    [Fact]
    public void Duplicate_CopiesJournalWithNewIds()
    {
        var hero = HeroWithJournal();
        hero.SetJournalPinned(hero.Journal[0].Id, true);

        var copy = hero.Duplicate(Monday.AddDays(30));

        Assert.Equal(Titles(hero.JournalEntries()), Titles(copy.JournalEntries()));
        Assert.Empty(hero.Journal.Select(entry => entry.Id).Intersect(copy.Journal.Select(entry => entry.Id)));
        Assert.Equal(hero.Journal[0].CreatedAt, copy.Journal[0].CreatedAt);
        Assert.Empty(copy.Validate());
    }
}
