using Arcanum.Domain;
using Arcanum.Server.Spells;

namespace Arcanum.Tests.Server;

public class SrdImportTests
{
    [Fact]
    public void Read_Returns339ValidSpellsWithDistinctIds()
    {
        var spells = SrdImport.Read();

        Assert.Equal(339, spells.Count);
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
        Assert.Contains("Using a Higher-Level Spell Slot.", bless.Description);
        Assert.Equal(ActionKind.Action, bless.CastingAction);
        Assert.Equal(1, bless.DurationMinutes);
        Assert.Equal("d4", bless.AttackDie);
        Assert.Equal("d4", bless.SaveDie);
    }

    [Fact]
    public void Read_CountsCantripsAndConcentration()
    {
        var spells = SrdImport.Read();
        Assert.Equal(27, spells.Count(s => s.IsCantrip));
        Assert.Equal(132, spells.Count(s => s.RequiresConcentration));
    }

    [Fact]
    public void Read_MapsSpellsThatTheCombatScreenDependsOn()
    {
        var spells = SrdImport.Read();

        var smite = spells.Single(s => s.Id == Spell.SrdId("divine-smite"));
        Assert.Equal(ActionKind.BonusAction, smite.CastingAction);
        Assert.False(smite.RequiresConcentration);

        var shieldOfFaith = spells.Single(s => s.Id == Spell.SrdId("shield-of-faith"));
        Assert.Equal(ActionKind.BonusAction, shieldOfFaith.CastingAction);
        Assert.Equal(2, shieldOfFaith.ArmorClassBonus);
        Assert.Equal(10, shieldOfFaith.DurationMinutes);
    }

    [Fact]
    public void DemoCharacterSpells_ExistInCatalog()
    {
        var catalog = SrdImport.Read().Select(s => s.Id).ToHashSet();
        var known = DemoCharacters.Aldric().Spellcasting!.KnownSpellIds;
        Assert.All(known, id => Assert.Contains(id, catalog));
    }

    [Fact]
    public void AllDemoCharacterSpells_ExistInCatalog()
    {
        var catalog = SrdImport.Read().Select(s => s.Id).ToHashSet();
        var known = DemoCharacters.All(DateTime.UtcNow).SelectMany(c => c.Spellcasting?.KnownSpellIds ?? []);
        Assert.All(known, id => Assert.Contains(id, catalog));
    }

    [Fact]
    public void ImportIfEmpty_RunsOnlyOnce()
    {
        using var database = new TestDatabase();

        using (var context = database.CreateContext())
        {
            Assert.Equal(339, SrdImport.ImportIfEmpty(context));
        }
        using (var context = database.CreateContext())
        {
            Assert.Equal(0, SrdImport.ImportIfEmpty(context));
            Assert.Equal(339, context.Spells.Count());
        }
    }
}
