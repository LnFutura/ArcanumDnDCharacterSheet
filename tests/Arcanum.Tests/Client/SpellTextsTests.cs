using Arcanum.Client.Components;
using Arcanum.Domain;

namespace Arcanum.Tests.Client;

/// <summary>Строки взяты из справочника SRD как есть: по ним видно, что перевод полей не теряет смысл.</summary>
public class SpellTextsTests
{
    [Theory]
    [InlineData("Evocation", "Воплощение")]
    [InlineData("abjuration", "Ограждение")]
    [InlineData("Chronurgy", "Chronurgy")]      // школы нет в SRD: остаётся как написана
    [InlineData("", "")]
    public void School_IsTranslated(string school, string expected)
    {
        Assert.Equal(expected, SpellTexts.School(new Spell { School = school }));
        Assert.Equal(8, SpellTexts.Schools.Count);
    }

    [Theory]
    [InlineData("Action", "Действие", null)]
    [InlineData("Bonus Action, which you take immediately after hitting a creature with a weapon", "Бонус", "which you take immediately after hitting a creature with a weapon")]
    [InlineData("Reaction, which you take when you are hit by an attack roll", "Реакция", "which you take when you are hit by an attack roll")]
    [InlineData("Action (Overgrowth) or 8 hours (Enrichment)", "Действие", null)]
    [InlineData("1 minute", "1 мин", null)]
    [InlineData("10 minutes", "10 мин", null)]
    [InlineData("1 hour", "1 ч", null)]
    [InlineData("24 hours", "24 ч", null)]
    public void Time_IsShortWithConditionApart(string castingTime, string expected, string? condition)
    {
        var spell = new Spell { CastingTime = castingTime };

        Assert.Equal(expected, SpellTexts.Time(spell));
        Assert.Equal(condition, SpellTexts.TimeCondition(spell));
    }

    [Theory]
    [InlineData("120 feet", "120 фт")]
    [InlineData("Self", "На себя")]
    [InlineData("Touch", "Касание")]
    [InlineData("Touch Component: V, S", "Касание")]         // хвост из справочника отрезается
    [InlineData("30 feet Component: V, S", "30 фт")]
    [InlineData("1 mile", "1 миля")]
    [InlineData("500 miles", "500 миль")]
    [InlineData("Sight", "В пределах видимости")]
    [InlineData("Unlimited", "Без ограничений")]
    [InlineData("Special", "Особая")]
    [InlineData("", "—")]
    public void Range_IsTranslated(string range, string expected)
    {
        Assert.Equal(expected, SpellTexts.Range(new Spell { Range = range }));
    }

    [Theory]
    [InlineData("V, S, M (a pearl worth 100+ GP)", "В, С, М", "a pearl worth 100+ GP")]
    [InlineData("V, S", "В, С", null)]
    [InlineData("S", "С", null)]
    [InlineData("V, M (льдинка)", "В, М", "льдинка")]
    [InlineData("", "—", null)]
    public void Components_SplitLettersAndMaterial(string components, string letters, string? material)
    {
        Assert.Equal((letters, material), SpellTexts.Components(new Spell { Components = components }));
    }

    [Theory]
    [InlineData("Instantaneous", false, "Мгновенно")]
    [InlineData("1 round", false, "1 раунд")]
    [InlineData("1 minute", false, "1 мин")]
    [InlineData("8 hours", false, "8 ч")]
    [InlineData("10 days", false, "10 дней")]
    [InlineData("1 day", false, "1 день")]
    [InlineData("Until dispelled", false, "Пока не рассеют")]
    [InlineData("Until dispelled or triggered", false, "Пока не рассеют или не сработает")]
    [InlineData("Special", false, "Особая")]
    [InlineData("Up to 1 hour", false, "До 1 ч")]
    [InlineData("up to 1 minute", true, "Концентрация, до 1 мин")]
    [InlineData("up to 6 rounds", true, "Концентрация, до 6 раундов")]
    [InlineData("Concentration up to 10 minutes", true, "Концентрация, до 10 мин")]
    [InlineData("", false, "—")]
    public void Duration_IsTranslated(string duration, bool concentration, string expected)
    {
        Assert.Equal(expected, SpellTexts.Duration(new Spell { Duration = duration, RequiresConcentration = concentration }));
    }

    [Fact]
    public void Description_SetsSlotScalingApart()
    {
        var command = new Spell
        {
            Source = SpellSource.Srd,
            Description = "You speak a one-word command.\n\nUsing a Higher-Level Spell Slot. You can affect one additional creature.",
        };
        Assert.Equal(("You speak a one-word command.", "You can affect one additional creature."), SpellTexts.Description(command));

        var fireBolt = new Spell { Description = "You hurl a mote of fire.\n\nCantrip Upgrade. The damage increases by 1d10." };
        Assert.Equal(("You hurl a mote of fire.", "The damage increases by 1d10."), SpellTexts.Description(fireBolt));

        Assert.Equal(("Просто текст.", null), SpellTexts.Description(new Spell { Description = " Просто текст. " }));
    }

    [Fact]
    public void TranslatedSpell_UsesRussianTextAsWhole()
    {
        var bless = new Spell
        {
            Id = Spell.SrdId("bless"), Name = "Bless", Source = SpellSource.Srd,
            Description = "You bless up to three creatures.\n\nUsing a Higher-Level Spell Slot. One more creature.",
        };

        var (text, scaling) = SpellTexts.Description(bless);

        Assert.StartsWith("Цели добавляют к4", text);
        Assert.Null(scaling);       // усиление уже внутри русского текста
        Assert.True(SpellTexts.IsTranslated(bless));
        Assert.Equal("SRD 5.2 · Bless", SpellTexts.SourceLabel(bless));
    }

    [Fact]
    public void SourceLabel_TellsWhereTextComesFrom()
    {
        Assert.Equal("SRD 5.2 · EN", SpellTexts.SourceLabel(new Spell { Name = "Fireball", Source = SpellSource.Srd }));
        Assert.Equal("Своё", SpellTexts.SourceLabel(new Spell { Name = "Ледяной шип", Source = SpellSource.Custom }));
        Assert.Equal("Заговоры", SpellTexts.LevelCaption(0));
        Assert.Equal("3 ур", SpellTexts.LevelCaption(3));
    }
}
