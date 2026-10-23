using Arcanum.Domain;

namespace Arcanum.Tests.Domain;

public class ConcentrationTests
{
    private static readonly Guid Bless = Guid.NewGuid();

    [Fact]
    public void Start_WithoutSpell_ActiveWithEmptySpell()
    {
        var concentration = new Concentration();
        concentration.Start();
        Assert.True(concentration.IsActive);
        Assert.Null(concentration.SpellId);
    }

    [Fact]
    public void SetSpell_ChangesOnlySpell()
    {
        var concentration = new Concentration();
        concentration.Start();
        concentration.SetSpell(Bless);
        Assert.True(concentration.IsActive);
        Assert.Equal(Bless, concentration.SpellId);
    }

    [Fact]
    public void Stop_ForgetsSpell()
    {
        var concentration = new Concentration();
        concentration.Start(Bless);
        concentration.Stop();
        Assert.False(concentration.IsActive);
        Assert.Null(concentration.SpellId);
    }
}
