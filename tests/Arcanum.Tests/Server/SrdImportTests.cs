using Arcanum.Domain;
using Arcanum.Server.Spells;

namespace Arcanum.Tests.Server;

public class SrdImportTests
{
    [Fact]
    public void Read_Returns319ValidSpellsWithDistinctIds()
    {
        var spells = SrdImport.Read();

        Assert.Equal(319, spells.Count);
        Assert.All(spells, s => Assert.Empty(s.Validate()));
        Assert.All(spells, s => Assert.Equal(SpellSource.Srd, s.Source));
        Assert.Equal(spells.Count, spells.Select(s => s.Id).Distinct().Count());
    }

    [Fact]
    public void Read_MapsBlessFields()
    {
        var bless = SrdImport.Read().Single(s => s.Id == Spell.SrdId("bless"));

        Assert.Equal("Bless", bless.Name);
        Assert.Equal(1, bless.Level);
        Assert.Equal("Enchantment", bless.School);
        Assert.True(bless.RequiresConcentration);
        Assert.False(bless.IsRitual);
        Assert.StartsWith("V, S, M (", bless.Components);
        Assert.Contains("At Higher Levels.", bless.Description);
    }

    [Fact]
    public void Read_CountsCantripsAndConcentration()
    {
        var spells = SrdImport.Read();
        Assert.Equal(24, spells.Count(s => s.IsCantrip));
        Assert.Equal(126, spells.Count(s => s.RequiresConcentration));
    }

    [Fact]
    public void DemoCharacterSpells_ExistInCatalog()
    {
        var catalog = SrdImport.Read().Select(s => s.Id).ToHashSet();
        var known = DemoCharacters.Aldric().Spellcasting!.KnownSpellIds;
        Assert.All(known, id => Assert.Contains(id, catalog));
    }

    [Fact]
    public void ImportIfEmpty_RunsOnlyOnce()
    {
        using var database = new TestDatabase();

        using (var context = database.CreateContext())
        {
            Assert.Equal(319, SrdImport.ImportIfEmpty(context));
        }
        using (var context = database.CreateContext())
        {
            Assert.Equal(0, SrdImport.ImportIfEmpty(context));
            Assert.Equal(319, context.Spells.Count());
        }
    }
}
