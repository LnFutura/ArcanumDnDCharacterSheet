using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class SpellAndDefenseTests
{
    [Theory]
    [InlineData(DamageRelation.Resist, 10, 5)]
    [InlineData(DamageRelation.Resist, 7, 3)]
    [InlineData(DamageRelation.Immune, 10, 0)]
    [InlineData(DamageRelation.Vulnerable, 10, 20)]
    public void Defense_AppliesMultiplier(DamageRelation relation, int damage, int expected)
    {
        var defense = new Defense { DamageType = DamageType.Fire, Relation = relation };
        Assert.Equal(expected, defense.Apply(damage));
    }

    [Fact]
    public void SrdId_IsStableAndDistinct()
    {
        Assert.Equal(Spell.SrdId("bless"), Spell.SrdId("bless"));
        Assert.NotEqual(Spell.SrdId("bless"), Spell.SrdId("aid"));
        Assert.NotEqual(Guid.Empty, Spell.SrdId("bless"));
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("Огненная стрела", -1)]
    [InlineData("Огненная стрела", 10)]
    public void Spell_InvalidNameOrLevel(string name, int level)
    {
        Assert.NotEmpty(new Spell { Name = name, Level = level }.Validate());
    }

    [Fact]
    public void Spell_ValidCustom()
    {
        Assert.Empty(new Spell { Name = "Огненная стрела", Level = 1 }.Validate());
    }
}
