using Arcanum.Client.Components;
using Arcanum.Domain;

namespace Arcanum.Tests.Client;

public class NotesTextsTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 13, 0, 0);

    [Theory]
    [InlineData(1, "1 запись")]
    [InlineData(4, "4 записи")]
    [InlineData(11, "11 записей")]
    [InlineData(21, "21 запись")]
    public void Count_AgreesWithNumber(int count, string expected)
    {
        Assert.Equal(expected, NotesTexts.Count(count));
    }

    [Fact]
    public void Date_ShowsYearOnlyForOtherYears()
    {
        Assert.Equal("12 декабря", NotesTexts.Date(new DateTime(2026, 12, 12, 23, 59, 0), Now));
        Assert.Equal("5 мая", NotesTexts.Date(new DateTime(2026, 5, 5), Now));
        Assert.Equal("31 декабря 2025", NotesTexts.Date(new DateTime(2025, 12, 31), Now));
    }

    [Fact]
    public void Edited_IsSilentForFreshEntry_AndRelativeForRecentDays()
    {
        var created = new DateTime(2026, 12, 5, 20, 0, 0);

        Assert.Null(NotesTexts.Edited(created, created, Now));
        // Запись создаётся и сразу дописывается: первые секунды правкой не считаются.
        Assert.Null(NotesTexts.Edited(created, created.AddSeconds(40), Now));

        Assert.Equal("изменено сегодня", NotesTexts.Edited(created, Now.AddHours(-3), Now));
        // «Вчера» считается по календарному дню, а не по суткам: 23:30 накануне — уже вчера.
        Assert.Equal("изменено вчера", NotesTexts.Edited(created, new DateTime(2026, 12, 13, 23, 30, 0), Now));
        Assert.Equal("изменено 7 декабря", NotesTexts.Edited(created, new DateTime(2026, 12, 7, 9, 0, 0), Now));
    }

    [Fact]
    public void IsLong_ByLengthOrByLines()
    {
        Assert.False(NotesTexts.IsLong(null));
        Assert.False(NotesTexts.IsLong("Гадалка у моста. Говорит загадками."));
        Assert.False(NotesTexts.IsLong("Арно\nВельна\nИвар"));
        Assert.True(NotesTexts.IsLong("Арно\nВельна\nИвар\nБрокк"));
        Assert.True(NotesTexts.IsLong(new string('а', 181)));
        Assert.False(NotesTexts.IsLong(new string('а', 180)));
    }

    [Theory]
    [InlineData("Законно-добрый", 0)]
    [InlineData("Нейтральный", 4)]
    [InlineData("Хаотично-злой", 8)]
    public void AlignmentCell_FollowsNineAlignmentsGrid(string alignment, int cell)
    {
        Assert.Equal(cell, NotesTexts.AlignmentCell(alignment));
    }

    [Fact]
    public void AlignmentCell_IsEmptyForUnknownOrMissing()
    {
        Assert.Null(NotesTexts.AlignmentCell(null));
        Assert.Null(NotesTexts.AlignmentCell("Без мировоззрения"));
    }

    [Fact]
    public void EveryCategory_HasTagFilterAndClass()
    {
        Assert.Equal(Enum.GetValues<JournalCategory>(), NotesTexts.Categories);
        Assert.Equal(["Задание", "Персонаж", "Место", "Разное"], NotesTexts.Categories.Select(NotesTexts.Tag));
        Assert.Equal(["Задания", "Персонажи", "Места", "Разное"], NotesTexts.Categories.Select(NotesTexts.Filter));
        Assert.Equal(4, NotesTexts.Categories.Select(NotesTexts.TagClass).Distinct().Count());
    }

    [Fact]
    public void Removed_NamesEntryByTitle()
    {
        Assert.Equal("Запись «Вальгрен» удалена", NotesTexts.Removed(new JournalEntry { Title = "Вальгрен" }));
        Assert.Equal("Запись удалена", NotesTexts.Removed(new JournalEntry { Text = "Арно должен нам 10 зм." }));
    }
}
