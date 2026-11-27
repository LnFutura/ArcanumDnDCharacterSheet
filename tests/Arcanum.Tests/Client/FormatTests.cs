using Arcanum.Client.Components;
using Arcanum.Domain;

namespace Arcanum.Tests.Client;

public class FormatTests
{
    [Fact]
    public void EverySkill_HasItsOwnName()
    {
        var names = Enum.GetValues<Skill>().Select(Format.SkillName).ToList();

        Assert.Equal(18, names.Distinct().Count());
        Assert.All(names, name => Assert.False(string.IsNullOrWhiteSpace(name)));
        Assert.Equal("Ловкость рук", Format.SkillName(Skill.SleightOfHand));
    }

    private static readonly DateTime Now = new(2026, 11, 1, 15, 0, 0);

    [Theory]
    [InlineData(0, "только что")]
    [InlineData(120, "сегодня")]
    [InlineData(60 * 24, "вчера")]
    [InlineData(60 * 24 * 2, "2 дня назад")]
    [InlineData(60 * 24 * 3, "3 дня назад")]
    [InlineData(60 * 24 * 5, "5 дней назад")]
    [InlineData(60 * 24 * 7, "неделю назад")]
    [InlineData(60 * 24 * 14, "2 недели назад")]
    [InlineData(60 * 24 * 30, "месяц назад")]
    [InlineData(60 * 24 * 90, "3 месяца назад")]
    [InlineData(60 * 24 * 150, "5 месяцев назад")]
    [InlineData(60 * 24 * 400, "больше года назад")]
    public void LastPlayed_ReadsLikeSpeech(int minutesAgo, string expected)
    {
        Assert.Equal(expected, Format.LastPlayed(Now.AddMinutes(-minutesAgo), Now));
    }

    [Fact]
    public void LastPlayed_UnknownForNeverChangedCharacter()
    {
        Assert.Null(Format.LastPlayed(default, Now));
    }

    [Fact]
    public void ClassStyle_FallsBackForUnknownClass()
    {
        Assert.Equal(80, ClassStyle.For("паладин ").Hue);
        Assert.Equal("✦", ClassStyle.For("Изобретатель").Glyph);
    }
}
