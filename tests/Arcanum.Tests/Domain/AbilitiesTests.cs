using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class AbilitiesTests
{
    [Theory]
    [InlineData(1, -5)]
    [InlineData(7, -2)]
    [InlineData(8, -1)]
    [InlineData(9, -1)]
    [InlineData(10, 0)]
    [InlineData(14, 2)]
    [InlineData(16, 3)]
    [InlineData(18, 4)]
    [InlineData(20, 5)]
    [InlineData(30, 10)]
    public void Modifier_RoundsDown(int score, int expected)
    {
        var ability = new AbilityScore { Score = score };
        Assert.Equal(expected, ability.Modifier);
    }

    [Fact]
    public void Get_ReturnsMatchingField()
    {
        var abilities = new Abilities();
        abilities.Charisma.Score = 17;
        abilities.Dexterity.Score = 12;

        Assert.Same(abilities.Charisma, abilities.Get(AbilityType.Charisma));
        Assert.Equal(17, abilities.Get(AbilityType.Charisma).Score);
        Assert.Equal(12, abilities.Get(AbilityType.Dexterity).Score);
    }

    [Fact]
    public void Get_CoversEveryEnumValue()
    {
        var abilities = new Abilities();
        foreach (var type in Enum.GetValues<AbilityType>())
        {
            Assert.NotNull(abilities.Get(type));
        }
    }
}
